# NetEvolve.HealthChecks.SQLite.Legacy

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.SQLite.Legacy?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Legacy/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SQLite.Legacy?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Legacy/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for SQLite databases, based on the [System.Data.SQLite](https://www.nuget.org/packages/System.Data.SQLite/) package.
The main purpose is to check if the SQLite database is available and if the database is online.

## Features

- Liveness check based on [`SQLitePCLRaw.lib.e_sqlite3`](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlite3/), [`System.Data.SQLite`](https://www.nuget.org/packages/System.Data.SQLite/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `sqlite`, `database`, `legacy` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.SQLite.Legacy
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.SQLite.Legacy
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.SQLite.Legacy" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.SQLite.Legacy;

var builder = services.AddHealthChecks();

builder.AddSQLiteLegacy("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### SQLite Liveness

The health check is a liveness check. It checks if the SQLite database is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.
If the database file does not exist, the health check will return `Unhealthy` and does not create the file. In-memory databases are not affected.
Only a URI file name with an explicit `mode=rwc` still creates the file.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.SQLite.Legacy` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.SQLite.Legacy;
```

Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

:heavy_exclamation_mark: The configuration of this package is compatible with the [NetEvolve.HealthChecks.SQLite](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite/) package. If you want to use the new package, you can simply replace the package and the configuration will be compatible.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `sqlite`, `database` and `legacy` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple SQLite instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSQLiteLegacy("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "SQLite": {
      "<name>": {
        "ConnectionString": "<connection string>",
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one SQLite instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddSQLiteLegacy("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSQLiteLegacy("<name>", options => ..., "sqlite", "database");
```

## Requirements

- .NET 10.0 or higher
- `SQLitePCLRaw.lib.e_sqlite3`, `System.Data.SQLite`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.SQLite**](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite/) - Contains HealthChecks for SQLite, based on the nuget package `Microsoft.Data.Sqlite`.
- [**NetEvolve.HealthChecks.SQLite.Devart**](https://www.nuget.org/packages/NetEvolve.HealthChecks.SQLite.Devart/) - Contains HealthChecks for SQLite, based on the nuget package `Devart.Data.SQLite`.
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
