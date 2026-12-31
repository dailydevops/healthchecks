# NetEvolve.HealthChecks.Seq

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Seq?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Seq/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Seq?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Seq/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for the [Seq](https://datalust.co/seq) logging server, based on the [Seq.Api](https://www.nuget.org/packages/Seq.Api/) package. The main purpose is to check if the Seq server is available.

## Features

- Liveness check based on [`Seq.Api`](https://www.nuget.org/packages/Seq.Api/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `seq`, `logging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Seq
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Seq
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Seq" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Seq;

var builder = services.AddHealthChecks();

builder.AddSeq("<name>", options =>
{
    options.Mode = <client_creation_mode>; // Optional, defaults to 'SeqClientCreationMode.ServiceProvider'
    options.KeyedService = "<key>"; // Optional, used when Mode set to 'SeqClientCreationMode.ServiceProvider'
    options.ServerUrl = "<server_url>"; // Required when Mode set to 'SeqClientCreationMode.ServerUrl'
    options.ApiKey = "<api_key>"; // Optional, used when Mode set to 'SeqClientCreationMode.ServerUrl'
    options.Timeout = 100; // Optional, defaults to 100 milliseconds

    // Optional, defaults to NetEvolve.HealthChecks.Seq.SeqHealthCheck.DefaultCommandAsync
    options.CommandAsync = async (connection, cancellationToken) => {
        // Your custom server pinging logic goes here.
        // Should return true if the command result is valid, false otherwise.
    };
});
```

## Usage

### Seq Liveness

The health check is a liveness check. It checks if the Seq server is reachable and available.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Seq;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `seq` and `logging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Seq instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSeq("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Seq": {
      "<name>": {
        "Mode": "<client_creation_mode>", // Optional, defaults to 'SeqClientCreationMode.ServiceProvider'
        "KeyedService": "<key>", // Optional, used when Mode set to 'SeqClientCreationMode.ServiceProvider'
        "ServerUrl": "<server_url>", // Required when Mode set to 'SeqClientCreationMode.ServerUrl'
        "ApiKey": "<api_key>", // Optional, used when Mode set to 'SeqClientCreationMode.ServerUrl'
        "Timeout": "<timeout>" // Optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddSeq("<name>", options =>
{
    options.Mode = <client_creation_mode>; // Optional, defaults to 'SeqClientCreationMode.ServiceProvider'
    options.KeyedService = "<key>"; // Optional, used when Mode set to 'SeqClientCreationMode.ServiceProvider'
    options.ServerUrl = "<server_url>"; // Required when Mode set to 'SeqClientCreationMode.ServerUrl'
    options.ApiKey = "<api_key>"; // Optional, used when Mode set to 'SeqClientCreationMode.ServerUrl'
    options.Timeout = 100; // Optional, defaults to 100 milliseconds

    // Optional, defaults to NetEvolve.HealthChecks.Seq.SeqHealthCheck.DefaultCommandAsync
    options.CommandAsync = async (connection, cancellationToken) => {
        // Your custom server pinging logic goes here.
        // Should return true if the command result is valid, false otherwise.
    };
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSeq("<name>", options => ..., "Seq", "observability");
```

## Requirements

- .NET 10.0 or higher
- `Seq.Api`, installed as a dependency of this package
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
