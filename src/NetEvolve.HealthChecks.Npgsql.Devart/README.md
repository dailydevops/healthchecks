# NetEvolve.HealthChecks.Npgsql.Devart

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Npgsql.Devart?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql.Devart/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Npgsql.Devart?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql.Devart/)

This package provides a health check for PostgreSQL, based on the [Devart.Data.PostgreSql](https://www.nuget.org/packages/Devart.Data.PostgreSql/) package.
The main purpose is to check if the PostgreSQL database is available and if the database is online.

:bulb: This package is available for .NET 8.0 and later.

:information_source: This package is not covered by integration tests, because the Devart driver requires a license.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Npgsql.Devart
```

## Health Check - NpgsqlDevart Liveness
The health check is a liveness check. It checks if the PostgreSQL database is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.
If the server does not answer, the health check stops waiting after 30 seconds, or after the configured timeout if that is longer.
The driver opens the connection synchronously. Therefore, a short connect timeout in the connection string is recommended, because an abandoned attempt occupies a thread until then.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Npgsql.Devart;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

:heavy_exclamation_mark: The configuration of this package is compatible with the [NetEvolve.HealthChecks.Npgsql](https://www.nuget.org/packages/NetEvolve.HealthChecks.Npgsql/) package. If you want to use the new package, you can simply replace the package and the configuration will be compatible.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `postgresql`, `database` and `devart` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple PostgreSQL instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddNpgsqlDevart("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "PostgreSql": {
      "<name>": {
        "ConnectionString": "<connection string>",
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```
The section `HealthChecks:Npgsql` is still supported. If both sections contain the same name, the values from `HealthChecks:PostgreSql` are used.

#### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you have only one PostgreSQL instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddNpgsqlDevart("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddNpgsqlDevart("<name>", options => ..., "postgresql", "database");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
