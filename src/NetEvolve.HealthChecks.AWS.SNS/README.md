# NetEvolve.HealthChecks.AWS.SNS

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS.SNS?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SNS?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for AWS Simple Notification Service (SNS), based on the [AWS SDK for .NET](https://www.nuget.org/packages/AWSSDK.SimpleNotificationService/) package.
The main purpose is to check that the SNS service is reachable and that the client can connect to it.

## Features

- Liveness check based on [`AWSSDK.SimpleNotificationService`](https://www.nuget.org/packages/AWSSDK.SimpleNotificationService/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `aws`, `sns`, `messaging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.AWS.SNS
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.AWS.SNS
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.AWS.SNS" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.AWS.SNS;

var builder = services.AddHealthChecks();

builder.AddSimpleNotificationService("<name>", options =>
{
        options.TopicName = "<topic-name>"; // required
        options.Subscription = "<subscription>"; // required, the subscription ARN or its last part
        options.ServiceUrl = "<service-url>"; // required if RegionEndpoint is not set, for example https://sns.eu-central-1.amazonaws.com
        options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // required if ServiceUrl is not set
        options.Mode = CreationMode.BasicAuthentication; // optional, uses the default AWS credentials if not specified
        options.AccessKey = "<access-key>"; // required for BasicAuthentication
        options.SecretKey = "<secret-key>"; // required for BasicAuthentication
        options.Timeout = 100; // optional, default is 100 milliseconds
        ... // other configuration
});
```

## Usage

### AWS SNS Liveness

The health check is a liveness check. It will check that the SNS service is reachable and that the client can connect to it.
If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. The timeout applies to all requests of a probe together.
If the service is not reachable, or the configured topic or subscription does not exist, the health check will return `Unhealthy`.

The ARN of the topic is looked up once and reused as long as the health check succeeds. Every probe requests the subscriptions of the topic, and the topic is looked up again after a failure.

:warning: `Subscription` is required. Earlier versions accepted an empty value, which matched any subscription of the topic.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.AWS.SNS` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.AWS.SNS;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `aws`, `sns` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AWSSNS` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddSimpleNotificationService("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "AWSSNS": {
            "<name>": {
                "ServiceUrl": "<service-url>", // required if RegionEndpoint is not set, for example https://sns.eu-central-1.amazonaws.com
                "RegionEndpoint": "<aws-region>", // required if ServiceUrl is not set, for example eu-central-1
                "Mode": "BasicAuthentication", // optional, uses the default AWS credentials if not specified
                "AccessKey": "<access-key>", // required for BasicAuthentication
                "SecretKey": "<secret-key>", // required for BasicAuthentication
                "TopicName": "<topic-name>", // required
                "Subscription": "<subscription>", // required, the subscription ARN or its last part
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one SNS topic to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddSimpleNotificationService("<name>", options =>
{
        options.TopicName = "<topic-name>"; // required
        options.Subscription = "<subscription>"; // required, the subscription ARN or its last part
        options.ServiceUrl = "<service-url>"; // required if RegionEndpoint is not set, for example https://sns.eu-central-1.amazonaws.com
        options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // required if ServiceUrl is not set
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
- At least one of the two values is required.

:warning: Earlier versions ignored `ServiceUrl` if `RegionEndpoint` was set as well. If you only want to use the region, remove any placeholder from `ServiceUrl`. They also ignored `RegionEndpoint` in the configuration section, it takes effect now.

### Credentials

Without `Mode`, the health check uses the default AWS credentials. To use `AccessKey` and `SecretKey`, set `Mode` to `BasicAuthentication`.

:warning: Keys without `Mode` are rejected, and the health check returns `Unhealthy`. Earlier versions ignored them and used the default AWS credentials.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSimpleNotificationService("<name>", options => ..., "sns");
```

## Requirements

- .NET 10.0 or higher
- `AWSSDK.SimpleNotificationService`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.AWS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS/) - Contains HealthChecks for various AWS services.
- [**NetEvolve.HealthChecks.AWS.CloudWatch**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.CloudWatch/) - Contains HealthChecks for AWS CloudWatch.
- [**NetEvolve.HealthChecks.AWS.DynamoDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.DynamoDB/) - Contains HealthChecks for AWS DynamoDB.
- [**NetEvolve.HealthChecks.AWS.EC2**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/) - Contains HealthChecks for AWS Elastic Compute Cloud (EC2).
- [**NetEvolve.HealthChecks.AWS.KMS**](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.KMS/) - Contains HealthChecks for AWS Key Management Service (KMS).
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
