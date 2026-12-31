# NetEvolve.HealthChecks.Odbc

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Odbc?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Odbc/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Odbc?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Odbc/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for all ODBC data sources, based on the [System.Data.Odbc](https://www.nuget.org/packages/System.Data.Odbc/) package.
The main purpose is to check if the ODBC data source is available and if the database is online.

## Features

- Liveness check based on [`System.Data.Odbc`](https://www.nuget.org/packages/System.Data.Odbc/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `odbc`, `database` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Odbc
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Odbc
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Odbc" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Odbc;

var builder = services.AddHealthChecks();

builder.AddOdbc("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.Command = "<command>"; // optional, default is "SELECT 1;"
});
```

## Usage

### ODBC Liveness

The health check is a liveness check. It checks if the ODBC data source is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Odbc;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `odbc` and `database` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple ODBC data sources to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddOdbc("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Odbc": {
      "<name>": {
        "ConnectionString": "<connection string>",
        "Timeout": "<timeout>", // optional, default is 100 milliseconds
        "Command": "<command>" // optional, default is "SELECT 1;"
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one ODBC data source to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddOdbc("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.Command = "<command>"; // optional, default is "SELECT 1;"
});
```

### Custom command

Not every data source accepts the default command `SELECT 1;`. Databases that require a `FROM` clause need their own command, for example `SELECT 1 FROM RDB$DATABASE` for Firebird, `SELECT 1 FROM SYSIBM.SYSDUMMY1` for DB2 or `SELECT 1 FROM dual` for Oracle.

:heavy_exclamation_mark: The command is executed as is. Never build it from untrusted input.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddOdbc("<name>", options => ..., "sqlserver", "database");
```

## Requirements

- .NET 10.0 or higher
- `System.Data.Odbc`, installed as a dependency of this package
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
