# NetEvolve.HealthChecks.InfluxDB

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.InfluxDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.InfluxDB/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.InfluxDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.InfluxDB/)

This package provides a health check for InfluxDB databases, based on the [InfluxDB.Client](https://www.nuget.org/packages/InfluxDB.Client/) package. The main purpose is to check if the database is available and if the database is online.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.InfluxDB
```

## Health Check - InfluxDB Liveness
The health check is a liveness check. It checks if the InfluxDB Server is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.InfluxDB;
```
The health check uses the `IInfluxDBClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.
```csharp
using InfluxDB.Client;

services.AddSingleton<IInfluxDBClient>(new InfluxDBClient("<url>", "<token>"));
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `influxdb` and `timeseries` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple InfluxDB instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddInfluxDB("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "InfluxDB": {
      "<name>": {
        "KeyedService": "<key>", // optional, must be given if you want to access a keyed service
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one InfluxDB Server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddInfluxDB("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddInfluxDB("<name>", options => ..., "InfluxDB", "database");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
