# NetEvolve.HealthChecks.AWS.CertificateManager

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS.CertificateManager?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CertificateManager/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.CertificateManager?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CertificateManager/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for AWS Certificate Manager (ACM), based on the [AWS SDK for .NET](https://www.nuget.org/packages/AWSSDK.CertificateManager/) package.
The main purpose is to check that the configured certificate is issued and does not expire soon.

## Features

- Liveness check based on [`AWSSDK.CertificateManager`](https://www.nuget.org/packages/AWSSDK.CertificateManager/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `aws`, `acm`, `certificate` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.AWS.CertificateManager
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.AWS.CertificateManager
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.AWS.CertificateManager" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.AWS.CertificateManager;

var builder = services.AddHealthChecks();

builder.AddAWSCertificateManager("<name>", options =>
{
    options.ServiceUrl = "<service-url>"; // required if RegionEndpoint is not set, for example https://acm.eu-central-1.amazonaws.com
    options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // required if ServiceUrl is not set
    options.CertificateArn = "<certificate-arn>"; // required
    options.Mode = CreationMode.BasicAuthentication; // optional, uses the default AWS credentials if not specified
    options.AccessKey = "<access-key>"; // required for BasicAuthentication
    options.SecretKey = "<secret-key>"; // required for BasicAuthentication
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.ExpiryThreshold = TimeSpan.FromDays(30); // optional, default is 30 days
    ... // other configuration
});
```

## Usage

### AWS Certificate Manager Liveness

The health check is a liveness check. It requests the description of the configured certificate. The certificate has to be `ISSUED`.
If the certificate expires within `ExpiryThreshold` (default is 30 days), or if the service needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the service is not reachable, or the certificate does not exist, is not issued or has expired, the health check will return `Unhealthy`.

The current time comes from the `TimeProvider` of the service collection, or from the system clock if none is registered.

The identity needs the permission `acm:DescribeCertificate`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.AWS.CertificateManager` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.AWS.CertificateManager;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `aws`, `acm` and `certificate` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AWSCertificateManager` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAWSCertificateManager("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "AWSCertificateManager": {
            "<name>": {
                "ServiceUrl": "<service-url>", // required if RegionEndpoint is not set, for example https://acm.eu-central-1.amazonaws.com
                "RegionEndpoint": "<aws-region>", // required if ServiceUrl is not set, for example eu-central-1
                "CertificateArn": "<certificate-arn>", // required
                "Mode": "BasicAuthentication", // optional, uses the default AWS credentials if not specified
                "AccessKey": "<access-key>", // required for BasicAuthentication
                "SecretKey": "<secret-key>", // required for BasicAuthentication
                "Timeout": "<timeout>", // optional, default is 100 milliseconds
                "ExpiryThreshold": "30.00:00:00" // optional, default is 30 days
            }
        }
    }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one certificate to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddAWSCertificateManager("<name>", options =>
{
    options.ServiceUrl = "<service-url>"; // required if RegionEndpoint is not set, for example https://acm.eu-central-1.amazonaws.com
    options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // required if ServiceUrl is not set
    options.CertificateArn = "<certificate-arn>"; // required
    options.Mode = CreationMode.BasicAuthentication; // optional, uses the default AWS credentials if not specified
    options.AccessKey = "<access-key>"; // required for BasicAuthentication
    options.SecretKey = "<secret-key>"; // required for BasicAuthentication
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.ExpiryThreshold = TimeSpan.FromDays(30); // optional, default is 30 days
    ... // other configuration
});
```

### Service URL and region

- If `ServiceUrl` is set, the health check always uses it. `RegionEndpoint` then only determines the region that is used to sign requests.
- If only `RegionEndpoint` is set, the health check uses the public AWS endpoint of that region.
- At least one of the two values is required.

:warning: Earlier versions ignored `ServiceUrl` if `RegionEndpoint` was set as well. If you only want to use the region, remove any placeholder from `ServiceUrl`. They also ignored `RegionEndpoint` in the configuration section, it takes effect now.

### Credentials

Without `Mode`, the health check uses the default AWS credentials. To use `AccessKey` and `SecretKey`, set `Mode` to `BasicAuthentication`.

:warning: Keys without `Mode` are rejected, and the health check returns `Unhealthy`. Earlier versions ignored them and used the default AWS credentials.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddAWSCertificateManager("<name>", options => ..., "acm");
```

## Requirements

- .NET 10.0 or higher
- `AWSSDK.CertificateManager`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.AWS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/) - Contains HealthChecks for various AWS services.
- [**NetEvolve.HealthChecks.AWS.CloudWatch**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/) - Contains HealthChecks for AWS CloudWatch.
- [**NetEvolve.HealthChecks.AWS.DynamoDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/) - Contains HealthChecks for AWS DynamoDB.
- [**NetEvolve.HealthChecks.AWS.EC2**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/) - Contains HealthChecks for AWS Elastic Compute Cloud (EC2).
- [**NetEvolve.HealthChecks.AWS.Kinesis**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.Kinesis/) - Contains HealthChecks for Amazon Kinesis Data Streams.
- [**NetEvolve.HealthChecks**](https://www.nuget.org/packages/NetEvolve.HealthChecks/) - Contains general application HealthChecks.

## Documentation

For complete documentation, please visit the [official documentation](https://github.com/dailydevops/healthchecks/blob/main/README.md).

## Contributing

Contributions are welcome! Please read the [Contributing Guidelines](https://github.com/dailydevops/healthchecks/blob/main/CONTRIBUTING.md) before submitting a pull request.

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/healthchecks/issues)
- **Documentation**: Read the full documentation at [https://github.com/dailydevops/healthchecks](https://github.com/dailydevops/healthchecks)

## Further reading

- [Configuration-First Health Checks for Modern .NET](https://daily-devops.net/posts/netevolve-healthchecks/): why the packages are driven by configuration
- [NetEvolve.HealthChecks 5.0: 27+ Targeted Probes, Zero Boilerplate](https://daily-devops.net/posts/healthchecks-5-0/): what changed in version 5.0

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/dailydevops/healthchecks/blob/main/LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
