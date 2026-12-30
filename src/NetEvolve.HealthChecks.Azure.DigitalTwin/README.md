# NetEvolve.HealthChecks.Azure.DigitalTwin

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.DigitalTwin?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.DigitalTwin?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/)

This package provides a health check for Azure Digital Twins, based on the [Azure.DigitalTwins.Core](https://www.nuget.org/packages/Azure.DigitalTwins.Core/) package. The main purpose is to check that the instance is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.DigitalTwin
```

## Health Check - Azure Digital Twins Availability
The health check is a liveness check. It requests the first page of models. An instance without models is healthy. If the instance needs longer than the configured timeout to respond, the health check will return `Degraded`. If the instance is not reachable, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.DigitalTwin` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.DigitalTwin;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `digitaltwin` and `iot` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureDigitalTwin` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureDigitalTwin("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureDigitalTwin": {
      "<name>": {
        "Mode": "DefaultAzureCredentials", // required
        "ServiceUri": "https://<instance>.api.<region>.digitaltwins.azure.net", // required
        "Timeout": 100 // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based
The second one is to use the options based approach. Therefore, you have to provide the configuration of the `DigitalTwinAvailableOptions`.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureDigitalTwin("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.ServiceUri = new Uri("https://<instance>.api.<region>.digitaltwins.azure.net");
    options.Timeout = 100;
});
```

### Client creation modes
- `ServiceProvider`: Retrieves the `DigitalTwinsClient` from the service provider, optionally as a keyed service (`KeyedService`).
- `DefaultAzureCredentials`: Uses the registered `TokenCredential`, or the `DefaultAzureCredential`. Requires `ServiceUri`.

The identity needs a role that allows reading models, for example `Azure Digital Twins Data Reader`.

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureDigitalTwin("<name>", options => ..., "azure");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
