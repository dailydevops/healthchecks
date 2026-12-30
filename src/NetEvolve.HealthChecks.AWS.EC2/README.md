# NetEvolve.HealthChecks.AWS.EC2

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.AWS.EC2?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.AWS.EC2?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.AWS.EC2/)

This package provides a health check for AWS Elastic Compute Cloud (EC2), based on the [AWS SDK for .NET](https://www.nuget.org/packages/AWSSDK.EC2/) package.
The main purpose is to check that the EC2 service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.AWS.EC2
```

## Health Check - AWS EC2 Liveness
The health check is a liveness check. It looks up the configured EC2 key pair to check that the EC2 service is reachable. The state of an EC2 instance is not checked.
If the service needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the service is not reachable, or the key pair does not exist, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.AWS.EC2;
```

Optionally, you can also add the namespace globally to your project by adding the following to your `GlobalUsings.cs` file.
```csharp
global using NetEvolve.HealthChecks.AWS.EC2;
```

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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddAWSEC2("<name>", options => ..., "ec2");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
