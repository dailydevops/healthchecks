# NetEvolve.HealthChecks.GCP.PubSub

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.GCP.PubSub?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.PubSub?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/)

This package provides a health check for Google Cloud Platform Pub/Sub, based on the [Google.Cloud.PubSub.V1](https://www.nuget.org/packages/Google.Cloud.PubSub.V1/) package. The main purpose is to check if the Pub/Sub service is available and accessible.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.GCP.PubSub
```

## Health Check - Pub/Sub Liveness
The health check is a liveness check. It checks if the Pub/Sub service is available and accessible.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`. An empty list of topics is a valid answer.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.GCP.PubSub;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `PublisherServiceApiClient` that is registered in the service collection.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `pubsub` and `gcp` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple Pub/Sub instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddPubSub("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "GCP": {
      "PubSub": {
        "<name>": {
          "ProjectName": "<project-id>", // required
          "KeyedService": "<key>", // optional, used when multiple clients are registered
          "Timeout": 100 // optional, default is 100 milliseconds
        }
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one Pub/Sub instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddPubSub("<name>", options =>
{
    options.ProjectName = "<project-id>"; // required
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddPubSub("<name>", options => ..., "pubsub", "gcp");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
