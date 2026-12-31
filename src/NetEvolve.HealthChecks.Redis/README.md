# NetEvolve.HealthChecks.Redis

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Redis?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redis/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Redis?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redis/)

This package provides a health check for Redis, based on the [StackExchange.Redis](https://www.nuget.org/packages/StackExchange.Redis/) package.
The main purpose is to check that the Redis is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Redis
```

## Health Check - Redis Liveness
The health check is a liveness check. It will check that the Redis is reachable and that the client can connect to it.
If the cluster needs longer than the configured timeout to respond, the health check will return `Degraded`. The time to establish the connection is included.
If the cluster is not reachable, the health check will return `Unhealthy`.

The `Mode` defines where the connection comes from.
- With `ServiceProvider`, which is the default, the health check uses an `IConnectionMultiplexer` that is registered in the service collection, and ignores the `ConnectionString`.
- With `Create`, the health check creates its own connection. The `ConnectionString` is required in this mode.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Redis` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Redis;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `redis` and `cache` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:RedisDatabase` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddRedis("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "RedisDatabase": {
      "<name>": {
        "ConnectionString": "<connection string>", // required when `Mode` is `Create`
        "Mode": "Create", // optional, default is `ServiceProvider`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one Redis instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddRedis("<name>", options =>
{
    options.ConnectionString = "<connection string>"; // required when `Mode` is `Create`
    options.Mode = ConnectionHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddRedis("<name>", options => ..., "redis");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
