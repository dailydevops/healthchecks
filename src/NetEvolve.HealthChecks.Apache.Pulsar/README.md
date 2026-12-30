# NetEvolve.HealthChecks.Apache.Pulsar

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.Pulsar?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Pulsar?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/)

This package provides a health check for Apache Pulsar, based on the [DotPulsar](https://www.nuget.org/packages/DotPulsar/) package. The main purpose is to check that the Pulsar service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Apache.Pulsar
```

## Health Check - Pulsar Service Availability
The health check is a liveness check. It will check that the Pulsar service is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The health check asks the broker for the last message id of a topic. No message is read or written. The client therefore needs the permission to consume from the configured topic, and the topic must exist or the broker must allow its automatic creation.

The client retries while the broker is unreachable. The health check stops waiting 10 seconds after the configured timeout and returns `Unhealthy`. With a timeout of `-1`, it waits until the broker answers or the probe is canceled.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.Pulsar` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.Pulsar;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `pulsar` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Pulsar` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddPulsar("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "Pulsar": {
            "<name>": {
                "KeyedService": "<name>", // optional, must be given if you want to access a keyed service
                "Topic": "<topic>", // optional, default is "persistent://public/default/healthcheck"
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Options based
The second one is to use the options based approach. Therefore, you have to create an instance of `PulsarOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddPulsar("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        options.Topic = "<topic>"; // optional, default is "persistent://public/default/healthcheck"
        options.Timeout = "<timeout>"; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddPulsar("<name>", options => ..., "pulsar");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
