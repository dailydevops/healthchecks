# NetEvolve.HealthChecks.OCI.Functions

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.OCI.Functions?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.Functions?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/)

This package contains a health check for [Oracle Cloud Infrastructure Functions](https://docs.oracle.com/en-us/iaas/), based on the [OCI.DotNetSDK.Functions](https://www.nuget.org/packages/OCI.DotNetSDK.Functions/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.OCI.Functions
```

## Health Check - Oracle Cloud Infrastructure Functions Liveness
The health check is a liveness check. It reads the metadata of the configured function. The function is not invoked, so the result does not say whether its code works.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the function does not exist, cannot be accessed or is not active, the health check will return `Unhealthy`.
Every check sends exactly one request. A retry configuration of the registered client does not apply to it.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.OCI.Functions;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `FunctionsManagementClient` that is registered in the service collection.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `functions` and `oci` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddOCIFunctions("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "OCI:Functions": {
      "<name>": {
        "FunctionId": "<function-ocid>", // required
        "KeyedService": "<key>", // optional, used when multiple clients are registered
        "Timeout": 100 // optional, timeout in milliseconds, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddOCIFunctions("<name>", options =>
{
    options.FunctionId = "<function-ocid>"; // required
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddOCIFunctions("<name>", options => ..., "oci");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
