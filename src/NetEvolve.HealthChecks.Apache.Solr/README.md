# NetEvolve.HealthChecks.Apache.Solr

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.Solr?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Solr?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Apache Solr, based on the [SolrNet.Core](https://www.nuget.org/packages/SolrNet.Core/) package.
The main purpose is to check that a Solr core or collection is reachable. The health check uses the ping endpoint of the core or collection.

## Features

- Liveness check based on [`SolrNet.Core`](https://www.nuget.org/packages/SolrNet.Core/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `solr`, `apache`, `search` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Apache.Solr
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Apache.Solr
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Apache.Solr" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Apache.Solr;

var builder = services.AddHealthChecks();

builder.AddSolr("my-solr", options =>
{
  options.BaseUrl = "http://localhost:8983/solr/<core>"; // must include the core or collection
  options.KeyedService = "<key>"; // optional, only used when `CreationMode` is `ServiceProvider`, when multiple clients are registered
  options.Timeout = 100; // milliseconds
  options.CreationMode = ClientCreationMode.Create; // default: ServiceProvider
});
```

## Usage

### Apache Solr Liveness

This health check verifies the reachability of a Solr core or collection via its ping endpoint `/admin/ping`.
- If the server responds slower than the configured timeout, the result is `Degraded`.
- If the server is not reachable or returns an error, the result is `Unhealthy`.

With `CreationMode` set to `Create`, a request ends 30 seconds after the configured timeout at the latest, and the result is `Unhealthy`. A client from the service provider uses its own request timeout.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.Solr` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.Solr;
```
You can register the health check via configuration or code. In both approaches you must provide a unique name.

## Configuration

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

## Requirements

- .NET 10.0 or higher
- `SolrNet.Core`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Apache.ActiveMq**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/) - Contains HealthChecks for Apache ActiveMq, based on the NuGet package `Apache.NMS.ActiveMQ`.
- [**NetEvolve.HealthChecks.Apache.Kafka**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/) - Contains HealthChecks for Apache Kafka, based on the NuGet package `Confluent.Kafka`.
- [**NetEvolve.HealthChecks.Apache.Pulsar**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/) - Contains HealthChecks for Pulsar, based on the nuget package `DotPulsar`.
- [**NetEvolve.HealthChecks.Apache.RocketMQ**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.RocketMQ/) - Contains HealthChecks for Apache RocketMQ, based on the NuGet package `RocketMQ.Client`.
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
