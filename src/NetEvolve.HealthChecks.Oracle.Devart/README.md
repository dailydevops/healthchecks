# NetEvolve.HealthChecks.Oracle.Devart

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Oracle.Devart?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle.Devart/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Oracle.Devart?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle.Devart/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Oracle databases, based on the [Devart.Data.Oracle](https://www.nuget.org/packages/Devart.Data.Oracle/) package.
The main purpose is to check if the Oracle database is available and if the database is online.

:information_source: This package is not covered by integration tests, because the Devart driver requires a license.

## Features

- Liveness check based on [`Devart.Data.Oracle`](https://www.nuget.org/packages/Devart.Data.Oracle/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `oracle`, `database`, `devart` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Oracle.Devart
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Oracle.Devart
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Oracle.Devart" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Oracle.Devart;
```

## Usage

### OracleDevart Liveness

The health check is a liveness check. It checks if the Oracle database is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.
If the server does not answer, the health check stops waiting after 30 seconds, or after the configured timeout if that is longer.
The driver opens the connection synchronously. Therefore, a short connect timeout in the connection string is recommended, because an abandoned attempt occupies a thread until then.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Oracle.Devart;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

:heavy_exclamation_mark: The configuration of this package is compatible with the [NetEvolve.HealthChecks.Oracle](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle/) package. If you want to use the new package, you can simply replace the package and the configuration will be compatible.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `oracle`, `database` and `devart` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple Oracle database instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddOracleDevart("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Oracle": {
      "<name>": {
        "ConnectionString": "<connection string>",
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you have only one Oracle database instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddOracleDevart("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddOracleDevart("<name>", options => ..., "oracle", "database");
```

## Requirements

- .NET 10.0 or higher
- `Devart.Data.Oracle`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Oracle**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Oracle/) - Contains HealthChecks for Oracle Databases, based on the nuget package `Oracle.ManagedDataAccess.Core`.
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
