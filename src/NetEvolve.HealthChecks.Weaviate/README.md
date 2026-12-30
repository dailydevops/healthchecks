# NetEvolve.HealthChecks.Weaviate

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Weaviate?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Weaviate/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Weaviate?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Weaviate/)

This package contains a health check for [Weaviate](https://weaviate.io/), based on the [Weaviate.Client](https://www.nuget.org/packages/Weaviate.Client/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Weaviate
```

## Health Check - Weaviate Liveness
The health check is a liveness check. It asks the instance whether it is ready to serve requests. No collection is read.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the instance is unreachable or not ready, the health check will return `Unhealthy`.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Weaviate;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `WeaviateClient` that is registered in the service collection.

:warning: A `WeaviateClient` that is initialized on first use cannot recover from a failed initialization, only a restart of the application helps. The health check does not start the initialization while the instance is unreachable or not ready, but the initialization can still fail for other reasons, for example an authentication error or an unreachable gRPC endpoint, or when the application itself uses the client during an outage. Therefore, we recommend the eager initialization of the client.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `weaviate` and `vectordb` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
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

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddWeaviate("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddWeaviate("<name>", options => ..., "vectordb");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
