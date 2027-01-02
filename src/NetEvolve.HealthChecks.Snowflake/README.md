# NetEvolve.HealthChecks.Snowflake

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Snowflake?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Snowflake/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Snowflake?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Snowflake/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Snowflake databases, based on the [Snowflake.Data](https://www.nuget.org/packages/Snowflake.Data/) package. The main purpose is to check if the database is available and if the database is online.

## Features

- Liveness check based on [`Snowflake.Data`](https://www.nuget.org/packages/Snowflake.Data/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `snowflake`, `database` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Snowflake
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Snowflake
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Snowflake" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Snowflake;

var builder = services.AddHealthChecks();

builder.AddSnowflake("<name>", options =>
{
    options.ConnectionString = "<connection string>"; // for example "account=<account>;user=<user>;password=<password>;connection_timeout=5"
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Snowflake Liveness

The health check is a liveness check. It opens a connection and runs the command `SELECT TRUE;`, which reads no table.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.
If the server does not answer, the health check will return `Unhealthy` after the `connection_timeout` of the connection string, or after the configured timeout if that is longer. The default of the driver is 300 seconds, so set `connection_timeout` to a value that fits the interval of your health checks.

Load the connection string from a secret store, because it contains credentials. Use a user with the least privileges.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Snowflake;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `snowflake` and `database` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Snowflake instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSnowflake("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Snowflake": {
      "<name>": {
        "ConnectionString": "<connection string>",
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one SQL Server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddSnowflake("<name>", options =>
{
    options.ConnectionString = "<connection string>"; // for example "account=<account>;user=<user>;password=<password>;connection_timeout=5"
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSnowflake("<name>", options => ..., "Snowflake", "database");
```

## Requirements

- .NET 10.0 or higher
- `Snowflake.Data`, installed as a dependency of this package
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
