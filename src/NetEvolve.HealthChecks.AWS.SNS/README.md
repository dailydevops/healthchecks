# NetEvolve.HealthChecks.AWS.SNS

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS.SNS?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SNS?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SNS/)

This package provides a health check for AWS Simple Notification Service (SNS), based on the [AWS SDK for .NET](https://www.nuget.org/packages/AWSSDK.SimpleNotificationService/) package.
The main purpose is to check that the SNS service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.AWS.SNS
```

## Health Check - AWS SNS Liveness
The health check is a liveness check. It will check that the SNS service is reachable and that the client can connect to it.
If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. The timeout applies to all requests of a probe together.
If the service is not reachable, or the configured topic or subscription does not exist, the health check will return `Unhealthy`.

The ARN of the topic is looked up once and reused as long as the health check succeeds. Every probe requests the subscriptions of the topic, and the topic is looked up again after a failure.

:warning: `Subscription` is required. Earlier versions accepted an empty value, which matched any subscription of the topic.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.AWS.SNS` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.AWS.SNS;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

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
        options.RegionEndpoint = RegionEndpoint.EUCentral1; // required if ServiceUrl is not set
        options.Mode = CreationMode.BasicAuthentication; // optional, uses the default AWS credentials if not specified
        options.AccessKey = "<access-key>"; // required for BasicAuthentication
        options.SecretKey = "<secret-key>"; // required for BasicAuthentication
        options.Timeout = "<timeout>"; // optional, default is 100 milliseconds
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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddSimpleNotificationService("<name>", options => ..., "sns");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
