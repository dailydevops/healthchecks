# NetEvolve.HealthChecks.Weaviate

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Weaviate?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Weaviate/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Weaviate?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Weaviate/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for [Weaviate](https://weaviate.io/), based on the [Weaviate.Client](https://www.nuget.org/packages/Weaviate.Client/) package.

## Features

- Liveness check based on [`Weaviate.Client`](https://www.nuget.org/packages/Weaviate.Client/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `weaviate`, `vectordb` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Weaviate
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Weaviate
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Weaviate" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Weaviate;

var builder = services.AddHealthChecks();

builder.AddWeaviate("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

## Usage

### Weaviate Liveness

The health check is a liveness check. It asks the instance whether it is ready to serve requests. No collection is read.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the instance is unreachable or not ready, the health check will return `Unhealthy`.

### Usage

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Weaviate;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `WeaviateClient` that is registered in the service collection.

:warning: A `WeaviateClient` that is initialized on first use cannot recover from a failed initialization, only a restart of the application helps. The health check does not start the initialization while the instance is unreachable or not ready, but the initialization can still fail for other reasons, for example an authentication error or an unreachable gRPC endpoint, or when the application itself uses the client during an outage. Therefore, we recommend the eager initialization of the client.

## Configuration

### Usage

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `weaviate` and `vectordb` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddWeaviate("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Weaviate": {
      "<name>": {
        "KeyedService": "<key>", // optional, used when multiple clients are registered
        "Timeout": 100 // optional, timeout in milliseconds, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddWeaviate("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddWeaviate("<name>", options => ..., "vectordb");
```

## Requirements

- .NET 10.0 or higher
- `Weaviate.Client`, installed as a dependency of this package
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
