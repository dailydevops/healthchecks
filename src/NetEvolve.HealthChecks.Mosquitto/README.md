# NetEvolve.HealthChecks.Mosquitto

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Mosquitto?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Mosquitto/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Mosquitto?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Mosquitto/)

This package provides a health check for Mosquitto MQTT broker, based on the [MQTTnet](https://www.nuget.org/packages/MQTTnet/) package. The main purpose is to check that the Mosquitto service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Mosquitto
```

## Health Check - Mosquitto Service Availability
The health check is a liveness check. It will check that the Mosquitto service is reachable and that the client is connected to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The health check uses the `IMqttClient` that is registered in the service collection, optionally as a keyed service. The client must be connected by your application. Every check sends a ping to the broker. If the broker does not respond within the `Timeout` of the client options, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Mosquitto` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Mosquitto;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `mosquitto`, `mqtt` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Mosquitto` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddMosquitto("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "Mosquitto": {
            "<name>": {
                "KeyedService": "<name>", // optional, must be given if you want to access a keyed service
                ..., // other configuration
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Options based
The second one is to use the options based approach. Therefore, you have to create an instance of `MosquittoOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddMosquitto("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        ...
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddMosquitto("<name>", options => ..., "mosquitto");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
