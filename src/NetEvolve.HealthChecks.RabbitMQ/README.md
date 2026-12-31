# NetEvolve.HealthChecks.RabbitMQ

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.RabbitMQ?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.RabbitMQ/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.RabbitMQ?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.RabbitMQ/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for RabbitMQ, based on the [RabbitMQ.Client](https://www.nuget.org/packages/RabbitMQ.Client/) package. The main purpose is to check that the RabbitMQ service is reachable and that the client can connect to it.

## Features

- Liveness check based on [`RabbitMQ.Client`](https://www.nuget.org/packages/RabbitMQ.Client/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `rabbitmq`, `messaging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.RabbitMQ
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.RabbitMQ
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.RabbitMQ" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.RabbitMQ;

var builder = services.AddHealthChecks();

builder.AddRabbitMQ("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        ...
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### RabbitMQ Service Availability

The health check is a liveness check. It will check that the RabbitMQ service is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.RabbitMQ` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.RabbitMQ;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `rabbitmq` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:RabbitMQ` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddRabbitMQ("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "RabbitMQ": {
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

The second one is to use the options based approach. Therefore, you have to create an instance of `RabbitMQOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddRabbitMQ("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        ...
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddRabbitMQ("<name>", options => ..., "rabbitmq");
```

## Requirements

- .NET 10.0 or higher
- `RabbitMQ.Client`, installed as a dependency of this package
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
