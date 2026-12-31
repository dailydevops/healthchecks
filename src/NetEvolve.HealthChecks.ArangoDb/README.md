# NetEvolve.HealthChecks.ArangoDb

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.ArangoDb?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.ArangoDb/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.ArangoDb?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.ArangoDb/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for ArangoDb databases, based on the [ArangoDBNetStandard](https://www.nuget.org/packages/ArangoDBNetStandard/) package. The main purpose is to check if the server is available and the database is online.

## Features

- Liveness check based on [`ArangoDBNetStandard`](https://www.nuget.org/packages/ArangoDBNetStandard/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `arangodb`, `database` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.ArangoDb
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.ArangoDb
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.ArangoDb" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.ArangoDb;

var builder = services.AddHealthChecks();

builder.AddArangoDb("<name>", options =>
{
    options.Mode = <client_creation_mode>; // Optional, defaults to 'ArangoDbClientCreationMode.ServiceProvider'
    options.KeyedService = "<key>"; // Optional, used when Mode set to 'ArangoDbClientCreationMode.ServiceProvider'
    options.TransportAddress = "<transport_address>"; // Required when Mode set to 'ArangoDbClientCreationMode.Internal'
    options.Username = "<username>"; // Used when Mode set to 'ArangoDbClientCreationMode.Internal' and required when Password is set
    options.Password = "<password>"; // Used when Mode set to 'ArangoDbClientCreationMode.Internal' and required when Username is set
    options.Timeout = 100; // Optional, defaults to 100 milliseconds
});
```

## Usage

### ArangoDb Liveness

The health check is a liveness check. It checks if the ArangoDb Server is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.ArangoDb;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `arangodb` and `database` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple ArangoDb instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddArangoDb("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "ArangoDb": {
      "<name>": {
        "Mode": "<client_creation_mode>", // Optional, defaults to 'ArangoDbClientCreationMode.ServiceProvider'
        "KeyedService": "<key>", // Optional, used when Mode set to 'ArangoDbClientCreationMode.ServiceProvider'
        "TransportAddress": "<transport_address>", // Required when Mode set to 'ArangoDbClientCreationMode.Internal'
        "Username": "<username>", // Used when Mode set to 'ArangoDbClientCreationMode.Internal' and required when Password is set
        "Password": "<password>", // Used when Mode set to 'ArangoDbClientCreationMode.Internal' and required when Username is set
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

builder.AddArangoDb("<name>", options =>
{
    options.Mode = <client_creation_mode>; // Optional, defaults to 'ArangoDbClientCreationMode.ServiceProvider'
    options.KeyedService = "<key>"; // Optional, used when Mode set to 'ArangoDbClientCreationMode.ServiceProvider'
    options.TransportAddress = "<transport_address>"; // Required when Mode set to 'ArangoDbClientCreationMode.Internal'
    options.Username = "<username>"; // Used when Mode set to 'ArangoDbClientCreationMode.Internal' and required when Password is set
    options.Password = "<password>"; // Used when Mode set to 'ArangoDbClientCreationMode.Internal' and required when Username is set
    options.Timeout = 100; // Optional, defaults to 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddArangoDb("<name>", options => ..., "ArangoDb", "graph");
```

## Requirements

- .NET 10.0 or higher
- `ArangoDBNetStandard`, installed as a dependency of this package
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
