# NetEvolve.HealthChecks.Couchbase

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Couchbase?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Couchbase/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Couchbase?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Couchbase/)

This package provides a health check for Couchbase databases, based on the [CouchbaseNetClient](https://www.nuget.org/packages/CouchbaseNetClient/) package. The main purpose is to check if the database is available and if the database is online.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Couchbase
```

## Health Check - Couchbase Liveness
The health check is a liveness check. It checks if the Couchbase Server is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

The health check pings the key-value and the query service. It is `Healthy` only if at least one endpoint was reported and all reported endpoints are available. The client reports only the endpoints it knows, so a missing key-value endpoint is not treated as a failure as long as another endpoint responds.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Couchbase;
```
The health check uses the `ICluster` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.
```csharp
using Couchbase;

services.AddSingleton<ICluster>(await Cluster.ConnectAsync("<connection string>", "<username>", "<password>"));
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `couchbase` and `nosql` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple Couchbase instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddCouchbase("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Couchbase": {
      "<name>": {
        "KeyedService": "<key>", // optional, must be given if you want to access a keyed service
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one NoSQL Server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddCouchbase("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddCouchbase("<name>", options => ..., "Couchbase", "database");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
