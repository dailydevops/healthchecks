# NetEvolve.HealthChecks.IbmMQ

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.IbmMQ?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.IbmMQ/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.IbmMQ?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.IbmMQ/)

This package provides a health check for IBM MQ, based on the [IBMMQDotnetClient](https://www.nuget.org/packages/IBMMQDotnetClient/) package. The main purpose is to check that the IBM MQ service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.IbmMQ
```

## Health Check - IBM MQ Service Availability
The health check is a liveness check. It will check that the IBM MQ service is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The health check uses the `MQQueueManager` that is registered in the service collection, optionally as a keyed service. Every check reads an attribute of the queue manager. This needs the `inq` authority on the queue manager, which the client already requires to connect.

By default, the client processes the calls of an `MQQueueManager` one after another. A long-running call of your application, for example a `Get` with a wait interval, therefore delays the health check. Register a separate `MQQueueManager` as a keyed service for the health check in that case. This is also required if you connect with `MQCNO_HANDLE_SHARE_NONE` or `MQCNO_HANDLE_SHARE_NO_BLOCK`.

If the network fails without closing the connection, the client can need several minutes to notice it. The health check returns `Unhealthy` after 30 seconds without an answer, or after the configured timeout if it is longer. Unlike in other health checks, this limit also applies if `Timeout` is `-1`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.IbmMQ` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.IbmMQ;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `ibmmq` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:IbmMQ` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddIbmMQ("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "IbmMQ": {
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
The second one is to use the options based approach. Therefore, you have to create an instance of `IbmMQOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddIbmMQ("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        ...
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddIbmMQ("<name>", options => ..., "ibmmq");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
