# NetEvolve.HealthChecks.Elasticsearch

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Elasticsearch?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Elasticsearch/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Elasticsearch?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Elasticsearch/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Elasticsearch services, based on the [Elastic.Clients.Elasticsearch](https://www.nuget.org/packages/Elastic.Clients.Elasticsearch/) package. The main purpose is to check if the server is available and the service is online.

## Features

- Liveness check based on [`Elastic.Clients.Elasticsearch`](https://www.nuget.org/packages/Elastic.Clients.Elasticsearch/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `elasticsearch`, `searchengine` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Elasticsearch
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Elasticsearch
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Elasticsearch" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Elasticsearch;

var builder = services.AddHealthChecks();

builder.AddElasticsearch("<name>", options =>
{
    options.Mode = <client_creation_mode>; // Optional, defaults to 'ElasticsearchClientCreationMode.ServiceProvider'
    options.KeyedService = "<key>"; // Optional, used when Mode set to 'ElasticsearchClientCreationMode.ServiceProvider'
    options.Username = "<username>"; // Used when Mode set to 'ElasticsearchClientCreationMode.UsernameAndPassword' and required when Password is set
    options.Password = "<password>"; // Used when Mode set to 'ElasticsearchClientCreationMode.UsernameAndPassword' and required when Username is set
    options.Timeout = 100; // Optional, defaults to 100 milliseconds
    
    foreach (var connectionString in connectionStrings) {
        options.ConnectionStrings.Add(connectionString); // Required when Mode set to 'ElasticsearchClientCreationMode.UsernameAndPassword'
    }
});
```

## Usage

### Elasticsearch Liveness

The health check is a liveness check. It checks if the Elasticsearch Server is available and if the service is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

In the mode `UsernameAndPassword`, a request is canceled 3 seconds after the configured timeout, or after 1 minute for an infinite timeout. The health check then uses the next node, and will return `Unhealthy` if no node responds.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Elasticsearch;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `elasticsearch` and `searchengine` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Elasticsearch instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddElasticsearch("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Elasticsearch": {
      "<name>": {
        "Mode": "<client_creation_mode>", // Optional, defaults to 'ElasticsearchClientCreationMode.ServiceProvider'
        "KeyedService": "<key>", // Optional, used when Mode set to 'ElasticsearchClientCreationMode.ServiceProvider'
        "Timeout": "<timeout>" // Optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddElasticsearch("<name>", options =>
{
    options.Mode = <client_creation_mode>; // Optional, defaults to 'ElasticsearchClientCreationMode.ServiceProvider'
    options.KeyedService = "<key>"; // Optional, used when Mode set to 'ElasticsearchClientCreationMode.ServiceProvider'
    options.Username = "<username>"; // Used when Mode set to 'ElasticsearchClientCreationMode.UsernameAndPassword' and required when Password is set
    options.Password = "<password>"; // Used when Mode set to 'ElasticsearchClientCreationMode.UsernameAndPassword' and required when Username is set
    options.Timeout = 100; // Optional, defaults to 100 milliseconds
    
    foreach (var connectionString in connectionStrings) {
        options.ConnectionStrings.Add(connectionString); // Required when Mode set to 'ElasticsearchClientCreationMode.UsernameAndPassword'
    }
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddElasticsearch("<name>", options => ..., "Elasticsearch", "elastic");
```

## Requirements

- .NET 10.0 or higher
- `Elastic.Clients.Elasticsearch`, installed as a dependency of this package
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
