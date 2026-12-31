# NetEvolve.HealthChecks.AWS.EC2

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS.EC2?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.EC2?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for AWS Elastic Compute Cloud (EC2), based on the [AWS SDK for .NET](https://www.nuget.org/packages/AWSSDK.EC2/) package.
The main purpose is to check that the EC2 service is reachable and that the client can connect to it.

## Features

- Liveness check based on [`AWSSDK.EC2`](https://www.nuget.org/packages/AWSSDK.EC2/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `aws`, `ec2`, `compute` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.AWS.EC2
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.AWS.EC2
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.AWS.EC2" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.AWS.EC2;

var builder = services.AddHealthChecks();

builder.AddAWSEC2("<name>", options =>
{
        options.KeyName = "<key-pair-name>"; // required, the name of an EC2 key pair
        options.ServiceUrl = "<service-url>"; // optional, for example https://ec2.eu-central-1.amazonaws.com
        options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // optional, uses default AWS region if neither ServiceUrl nor RegionEndpoint is specified
        options.Mode = CreationMode.BasicAuthentication; // optional, uses the default AWS credentials if not specified
        options.AccessKey = "<access-key>"; // required for BasicAuthentication
        options.SecretKey = "<secret-key>"; // required for BasicAuthentication
        options.Timeout = 100; // optional, default is 100 milliseconds
        ... // other configuration
});
```

## Usage

### AWS EC2 Liveness

The health check is a liveness check. It looks up the configured EC2 key pair to check that the EC2 service is reachable. The state of an EC2 instance is not checked.
If the service needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the service is not reachable, or the key pair does not exist, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.AWS.EC2;
```

Optionally, you can also add the namespace globally to your project by adding the following to your `GlobalUsings.cs` file.
```csharp
global using NetEvolve.HealthChecks.AWS.EC2;
```

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the health check in the UI. **Required**.
- `options`: The configuration options for the health check. **Optional**.
- `tags`: The tags for the health check. **Optional**.
  - `aws`: This tag is always assigned to the health check.
  - `ec2`: This tag is always assigned to the health check.
  - `compute`: This tag is always assigned to the health check.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AWSEC2` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAWSEC2("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "AWSEC2": {
            "<name>": {
                "KeyName": "<key-pair-name>", // required, the name of an EC2 key pair
                "ServiceUrl": "<service-url>", // optional, for example https://ec2.eu-central-1.amazonaws.com
                "RegionEndpoint": "<aws-region>", // optional, for example eu-central-1, uses default AWS region if neither ServiceUrl nor RegionEndpoint is specified
                "Mode": "BasicAuthentication", // optional, uses the default AWS credentials if not specified
                "AccessKey": "<access-key>", // required for BasicAuthentication
                "SecretKey": "<secret-key>", // required for BasicAuthentication
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one EC2 service to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddAWSEC2("<name>", options =>
{
        options.KeyName = "<key-pair-name>"; // required, the name of an EC2 key pair
        options.ServiceUrl = "<service-url>"; // optional, for example https://ec2.eu-central-1.amazonaws.com
        options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // optional, uses default AWS region if neither ServiceUrl nor RegionEndpoint is specified
        options.Mode = CreationMode.BasicAuthentication; // optional, uses the default AWS credentials if not specified
        options.AccessKey = "<access-key>"; // required for BasicAuthentication
        options.SecretKey = "<secret-key>"; // required for BasicAuthentication
        options.Timeout = 100; // optional, default is 100 milliseconds
        ... // other configuration
});
```

### Service URL and region

- If `ServiceUrl` is set, the health check always uses it. `RegionEndpoint` then only determines the region that is used to sign requests.
- If only `RegionEndpoint` is set, the health check uses the public AWS endpoint of that region.
- If neither value is set, the health check uses the default region of the AWS SDK, for example from `AWS_REGION`.

:warning: Earlier versions ignored `ServiceUrl` if `RegionEndpoint` was set as well. If you only want to use the region, remove any placeholder from `ServiceUrl`. They also ignored `RegionEndpoint` in the configuration section, it takes effect now.

### Credentials

Without `Mode`, the health check uses the default AWS credentials. To use `AccessKey` and `SecretKey`, set `Mode` to `BasicAuthentication`.

:warning: Keys without `Mode` are rejected, and the health check returns `Unhealthy`. Earlier versions ignored them and used the default AWS credentials.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddAWSEC2("<name>", options => ..., "ec2");
```

## Requirements

- .NET 10.0 or higher
- `AWSSDK.EC2`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.AWS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/) - Contains HealthChecks for various AWS services.
- [**NetEvolve.HealthChecks.AWS.CloudWatch**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/) - Contains HealthChecks for AWS CloudWatch.
- [**NetEvolve.HealthChecks.AWS.DynamoDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/) - Contains HealthChecks for AWS DynamoDB.
- [**NetEvolve.HealthChecks.AWS.KMS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.KMS/) - Contains HealthChecks for AWS Key Management Service (KMS).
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
