# NetEvolve.HealthChecks.Cassandra

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Cassandra?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Cassandra/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Cassandra?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Cassandra/)

This package provides a health check for Cassandra databases, based on the [CassandraCSharpDriver](https://www.nuget.org/packages/CassandraCSharpDriver/) package. The main purpose is to check if the database is available and if the database is online.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Cassandra
```

## Health Check - Cassandra Liveness
The health check is a liveness check. It checks if the Cassandra Server is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Cassandra;
```
The health check uses the `ICluster` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.
```csharp
using Cassandra;

services.AddSingleton<ICluster>(Cluster.Builder().AddContactPoint("<contact point>").Build());
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration-based approach.
- `tags`: The tags for the health check. The tags `cassandra` and `nosql` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration-based
The first one is to use the configuration-based approach. This approach is recommended if you have multiple Cassandra instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddCassandra("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Cassandra": {
      "<name>": {
        "KeyedService": "<key>", // optional, must be given if you want to access a keyed service
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder-based
The second approach is to use the builder-based approach. This approach is recommended if you only have one NoSQL Server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddCassandra("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddCassandra("<name>", options => ..., "Cassandra", "database");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
