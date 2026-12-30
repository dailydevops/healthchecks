# NetEvolve.HealthChecks.Azure.IotHub

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.IotHub?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.IotHub/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.IotHub?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.IotHub/)

This package provides a health check for Azure IoT Hub, based on the [Microsoft.Azure.Devices](https://www.nuget.org/packages/Microsoft.Azure.Devices/) package. The main purpose is to check that the hub is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.IotHub
```

## Health Check - Azure IoT Hub Availability
The health check is a liveness check. It requests the service statistics of the hub. If the hub needs longer than the configured timeout to respond, the health check will return `Degraded`. If the hub is not reachable, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.IotHub` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.IotHub;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `iothub` and `iot` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureIotHub` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureIotHub("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureIotHub": {
      "<name>": {
        "Mode": "DefaultAzureCredentials", // required
        "HostName": "<hub>.azure-devices.net", // required
        "Timeout": 100 // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based
The second one is to use the options based approach. Therefore, you have to provide the configuration of the `IotHubAvailableOptions`.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureIotHub("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.HostName = "<hub>.azure-devices.net";
    options.Timeout = 100;
});
```

### Client creation modes
- `ServiceProvider`: Retrieves the `ServiceClient` from the service provider, optionally as a keyed service (`KeyedService`).
- `DefaultAzureCredentials`: Uses the registered `TokenCredential`, or the `DefaultAzureCredential`. Requires `HostName`. The time to acquire a token counts toward the timeout.
- `ConnectionString`: Requires `ConnectionString`.

The identity or the shared access policy needs read access to the registry.

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureIotHub("<name>", options => ..., "azure");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
