# NetEvolve.HealthChecks.Azure.AppConfiguration

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.AppConfiguration?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.AppConfiguration?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/)

This package contains a health check for [Azure App Configuration](https://learn.microsoft.com/azure/azure-app-configuration/), based on the [Azure.Data.AppConfiguration](https://www.nuget.org/packages/Azure.Data.AppConfiguration/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.AppConfiguration
```

## Health Check - Azure App Configuration Liveness
The health check is a liveness check. It requests a single configuration setting. The value of the setting is never part of the result.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the setting does not exist or the store cannot be accessed, the health check will return `Unhealthy`.

:warning: Every execution sends a request that counts against the [request quota](https://learn.microsoft.com/azure/azure-app-configuration/faq#are-there-any-limits-on-the-number-of-requests-made-to-app-configuration) of the store. A store in the Free tier allows 1,000 requests per day and then rejects all requests until midnight UTC, including those of your application. Use a longer interval for such a store and take the number of instances into account. For health check publishers, set `HealthCheckRegistration.Period`. For external probes that call a health endpoint, change the interval of the caller.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Azure.AppConfiguration;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `ConfigurationClient` that is registered in the service collection.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure` and `appconfiguration` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureAppConfiguration("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureAppConfiguration": {
      "<name>": {
        "Key": "<key>", // required
        "Label": "<label>", // optional, by default the setting without a label is requested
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

builder.AddAzureAppConfiguration("<name>", options =>
{
    options.Key = "<key>"; // required
    options.Label = "<label>"; // optional, by default the setting without a label is requested
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureAppConfiguration("<name>", options => ..., "appconfiguration");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
