# NetEvolve.HealthChecks.Garnet

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Garnet?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Garnet/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Garnet?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Garnet/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Microsoft Garnet, based on the [Microsoft.Garnet](https://www.nuget.org/packages/Microsoft.Garnet/) package.
The main purpose is to check that the Garnet server is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Microsoft.Garnet`](https://www.nuget.org/packages/Microsoft.Garnet/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `garnet`, `cache` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Garnet
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Garnet
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Garnet" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Garnet;

var builder = services.AddHealthChecks();

builder.AddGarnet("<name>", options =>
{
    options.Hostname = "<hostname>"; // required when `Mode` is `Create`
    options.Port = <port>; // required when `Mode` is `Create`
    options.Mode = ConnectionHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Garnet Liveness

The health check is a liveness check. It checks that the Garnet server is reachable and that the client can connect to it.
If the server needs longer than the configured timeout to respond, the health check will return `Degraded`. The time to establish the connection is included.
If the server is not reachable, the health check will return `Unhealthy`.

The `Mode` defines where the client comes from.
- With `ServiceProvider`, which is the default, the health check uses a `GarnetClient` that is registered in the service collection, and ignores `Hostname` and `Port`.
- With `Create`, the health check creates its own client. `Hostname` and `Port` are required in this mode.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Garnet` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Garnet;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `garnet` and `cache` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Garnet instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddGarnet("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "GarnetDatabase": {
      "<name>": {
        "Hostname": "<hostname>", // required when `Mode` is `Create`
        "Port": "<port>", // required when `Mode` is `Create`
        "Mode": "Create", // optional, default is `ServiceProvider`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one Garnet instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddGarnet("<name>", options =>
{
    options.Hostname = "<hostname>"; // required when `Mode` is `Create`
    options.Port = <port>; // required when `Mode` is `Create`
    options.Mode = ConnectionHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddGarnet("<name>", options => ..., "garnet");
```

## Requirements

- .NET 10.0 or higher
- `Microsoft.Garnet`, installed as a dependency of this package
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
