# NetEvolve.HealthChecks.Apache.Solr

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.Solr?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Solr?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/)

This package provides a health check for Apache Solr, based on the [SolrNet.Core](https://www.nuget.org/packages/SolrNet.Core/) package.
The main purpose is to check that a Solr core or collection is reachable. The health check uses the ping endpoint of the core or collection.

:bulb: This package targets .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Apache.Solr
```

## Health Check - Apache Solr Liveness
This health check verifies the reachability of a Solr core or collection via its ping endpoint `/admin/ping`.
- If the server responds slower than the configured timeout, the result is `Degraded`.
- If the server is not reachable or returns an error, the result is `Unhealthy`.

With `CreationMode` set to `Create`, a request ends 30 seconds after the configured timeout at the latest, and the result is `Unhealthy`. A client from the service provider uses its own request timeout.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.Solr` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.Solr;
```
You can register the health check via configuration or code. In both approaches you must provide a unique name.

### Parameters
- `name`: Unique health check name used to match configuration.
- `options`: Optional configuration when using the builder approach. Supported options: `BaseUrl` (URL including the core or collection, required when `CreationMode` is `Create`), `Timeout` (milliseconds), `CreationMode` (`Create` or `ServiceProvider`), and `KeyedService` (service key of the registered client, only used when `CreationMode` is `ServiceProvider`).
- `tags`: Optional tags appended to the defaults. The tags `solr`, `apache`, and `search` are always included.

### Variant 1: Configuration based
Add a configuration section under `HealthChecks:Solr` in `appsettings.json`, then register by name.
```csharp
var builder = services.AddHealthChecks();

builder.AddSolr("<name>");
```

Example `appsettings.json`:
```json
{
  "HealthChecks": {
    "Solr": {
      "my-solr": {
        "BaseUrl": "http://localhost:8983/solr/<core>", // must include the core or collection
        "KeyedService": "<key>", // optional, only used when `CreationMode` is `ServiceProvider`, when multiple clients are registered
        "Timeout": 100,
        "CreationMode": "Create" // or "ServiceProvider" when Solr client is registered in DI
      }
    }
  }
}
```

### Variant 2: Builder based
Use this approach when values are dynamic or you have a single instance.
```csharp
var builder = services.AddHealthChecks();

builder.AddSolr("my-solr", options =>
{
  options.BaseUrl = "http://localhost:8983/solr/<core>"; // must include the core or collection
  options.KeyedService = "<key>"; // optional, only used when `CreationMode` is `ServiceProvider`, when multiple clients are registered
  options.Timeout = 100; // milliseconds
  options.CreationMode = ClientCreationMode.Create; // default: ServiceProvider
});
```

Example `Program.cs` registration and endpoint exposure:
```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks()
  .AddSolr("my-solr");

var app = builder.Build();

app.MapHealthChecks("/health");

app.Run();
```

When using `CreationMode = ServiceProvider`, ensure an `ISolrBasicReadOnlyOperations<string>` client is registered in DI before adding the health check.

### Tags
You can provide additional tags to group or filter health checks.

```csharp
var builder = services.AddHealthChecks();

builder.AddSolr("my-solr", options => { /* ... */ }, "critical", "liveness");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
