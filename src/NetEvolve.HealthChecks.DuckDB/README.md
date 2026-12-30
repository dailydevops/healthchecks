# NetEvolve.HealthChecks.DuckDB

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.DuckDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.DuckDB/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.DuckDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.DuckDB/)

This package provides a health check for DuckDB databases, based on the [DuckDB.NET.Data](https://www.nuget.org/packages/DuckDB.NET.Data/) package.
The main purpose is to check if the DuckDB database is available and if the database is online.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.DuckDB
```

> **Warning**
This package does not contain the native DuckDB library, and neither does `DuckDB.NET.Data`. Without the library, the health check always returns `Unhealthy`. You have to add one of the following packages to your project, unless it already references one of them:
- [DuckDB.NET.Bindings.Full](https://www.nuget.org/packages/DuckDB.NET.Bindings.Full/)
- [DuckDB.NET.Data.Full](https://www.nuget.org/packages/DuckDB.NET.Data.Full/)

## Health Check - DuckDB Liveness
The health check is a liveness check. It checks if the DuckDB database is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.
If the database file does not exist, the health check will return `Unhealthy` and does not create the file. In-memory databases are not affected.

DuckDB runs within your application, and the health check opens a new connection for every execution.
- If your application holds no connection to the same database file, every execution starts and stops a complete DuckDB instance, which can take longer than the default timeout. Keep a connection open, so that the health check reuses the loaded instance.
- With `:memory:`, the health check uses a new, empty database. This only checks that the DuckDB engine works, not the in-memory database of your application.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.DuckDB` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.DuckDB;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `duckdb` and `database` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple DuckDB instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddDuckDB("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "DuckDB": {
      "<name>": {
        "ConnectionString": "<connection string>",
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one DuckDB instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddDuckDB("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddDuckDB("<name>", options => ..., "duckdb", "database");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
