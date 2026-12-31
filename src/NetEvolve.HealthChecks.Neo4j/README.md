# NetEvolve.HealthChecks.Neo4j

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Neo4j?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Neo4j/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Neo4j?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Neo4j/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Neo4j databases, based on the [Neo4j.Driver](https://www.nuget.org/packages/Neo4j.Driver/) package. The main purpose is to check if the database is available and if the database is online.

## Features

- Liveness check based on [`Neo4j.Driver`](https://www.nuget.org/packages/Neo4j.Driver/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `neo4j`, `graph` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Neo4j
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Neo4j
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Neo4j" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Neo4j;

var builder = services.AddHealthChecks();

builder.AddNeo4j("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.DefaultAccessMode = AccessMode.Write; // optional, default is AccessMode.Write (namespace Neo4j.Driver)
    options.Database = "<database>"; // optional, default is the home database of the user
});
```

## Usage

### Neo4j Liveness

The health check is a liveness check. It checks if the Neo4j Server is available and if the database is online.
Without the `Database` setting, this is the home database of the driver's user.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

The session uses write access by default. With the routing scheme `neo4j://`, a cluster without a leader is therefore reported as `Unhealthy`.
Applications which only read can set `DefaultAccessMode` to `Read`, then the check stays `Healthy` as long as a server accepts reads. The loss of the leader goes unnoticed in this case.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Neo4j;
```
The health check uses the `IDriver` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.
```csharp
using Neo4j.Driver;

services.AddSingleton<IDriver>(GraphDatabase.Driver("<uri>", AuthTokens.Basic("<username>", "<password>")));
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `neo4j` and `graph` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Neo4j instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddNeo4j("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Neo4j": {
      "<name>": {
        "KeyedService": "<key>", // optional, must be given if you want to access a keyed service
        "Timeout": "<timeout>", // optional, default is 100 milliseconds
        "DefaultAccessMode": "Write", // optional, "Read" or "Write", default is "Write"
        "Database": "<database>" // optional, default is the home database of the user
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one Neo4j Server instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddNeo4j("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.DefaultAccessMode = AccessMode.Write; // optional, default is AccessMode.Write (namespace Neo4j.Driver)
    options.Database = "<database>"; // optional, default is the home database of the user
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddNeo4j("<name>", options => ..., "Neo4j", "database");
```

## Requirements

- .NET 10.0 or higher
- `Neo4j.Driver`, installed as a dependency of this package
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
