# NetEvolve.HealthChecks.Redis

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Redis?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redis/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Redis?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redis/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Redis, based on the [StackExchange.Redis](https://www.nuget.org/packages/StackExchange.Redis/) package.
The main purpose is to check that the Redis is reachable and that the client can connect to it.

## Features

- Liveness check based on [`StackExchange.Redis`](https://www.nuget.org/packages/StackExchange.Redis/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `redis`, `cache` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Redis
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Redis
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Redis" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Redis;

var builder = services.AddHealthChecks();

builder.AddRedis("<name>", options =>
{
    options.ConnectionString = "<connection string>"; // required when `Mode` is `Create`
    options.Mode = ConnectionHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Redis Liveness

The health check is a liveness check. It will check that the Redis is reachable and that the client can connect to it.
If the cluster needs longer than the configured timeout to respond, the health check will return `Degraded`. The time to establish the connection is included.
If the cluster is not reachable, the health check will return `Unhealthy`.

The `Mode` defines where the connection comes from.
- With `ServiceProvider`, which is the default, the health check uses an `IConnectionMultiplexer` that is registered in the service collection, and ignores the `ConnectionString`.
- With `Create`, the health check creates its own connection. The `ConnectionString` is required in this mode.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Redis` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Redis;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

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

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddRedis("<name>", options => ..., "redis");
```

## Requirements

- .NET 10.0 or higher
- `StackExchange.Redis`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks**](https://www.nuget.org/packages/NetEvolve.HealthChecks/) - Contains general application HealthChecks.

## Documentation

For complete documentation, please visit the [official documentation](https://github.com/dailydevops/healthchecks/blob/main/README.md).

## Contributing

Contributions are welcome! Please read the [Contributing Guidelines](https://github.com/dailydevops/healthchecks/blob/main/CONTRIBUTING.md) before submitting a pull request.

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/healthchecks/issues)
- **Documentation**: Read the full documentation at [https://github.com/dailydevops/healthchecks](https://github.com/dailydevops/healthchecks)

## Further reading

- [Configuration-First Health Checks for Modern .NET](https://daily-devops.net/posts/netevolve-healthchecks/): why the packages are driven by configuration
- [NetEvolve.HealthChecks 5.0: 27+ Targeted Probes, Zero Boilerplate](https://daily-devops.net/posts/healthchecks-5-0/): what changed in version 5.0

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/dailydevops/healthchecks/blob/main/LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
