# NetEvolve.HealthChecks.AWS.SystemsManager

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS.SystemsManager?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SystemsManager/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.SystemsManager?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.SystemsManager/)

This package provides a health check for AWS Systems Manager Parameter Store, based on the [AWS SDK for .NET](https://www.nuget.org/packages/AWSSDK.SimpleSystemsManagement/) package.
The main purpose is to check that the configured parameter is reachable and usable.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.AWS.SystemsManager
```

## Health Check - AWS SystemsManager Liveness
The health check is a liveness check. It reads the configured parameter. Encrypted parameters are read without decryption, and the value is never part of the result.
If the service needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the service is not reachable or the parameter does not exist or cannot be used, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.AWS.SystemsManager` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.AWS.SystemsManager;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `aws`, `systemsmanager` and `parameterstore` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AWSSystemsManager` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAWSSystemsManager("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "AWSSystemsManager": {
            "<name>": {
                "ServiceUrl": "<service-url>", // required if RegionEndpoint is not set, for example https://ssm.eu-central-1.amazonaws.com
                "RegionEndpoint": "<aws-region>", // required if ServiceUrl is not set, for example eu-central-1
                "ParameterName": "<parameter-name>", // required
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
The second approach is to use the builder based approach. This approach is recommended if you only have one parameter to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddAWSSystemsManager("<name>", options =>
{
    options.ServiceUrl = "<service-url>"; // required if RegionEndpoint is not set, for example https://ssm.eu-central-1.amazonaws.com
    options.RegionEndpoint = Amazon.RegionEndpoint.EUCentral1; // required if ServiceUrl is not set
    options.ParameterName = "<parameter-name>"; // required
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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddAWSSystemsManager("<name>", options => ..., "systemsmanager");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
