# NetEvolve.HealthChecks.Azure.ApplicationInsights

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

[![Nuget](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)
[![Nuget](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)

This package provides health checks for Azure Application Insights, allowing you to monitor the availability and connectivity of your telemetry tracking.

## Features

- Liveness check based on [`Microsoft.ApplicationInsights`](https://www.nuget.org/packages/Microsoft.ApplicationInsights/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `azure`, `applicationinsights`, `telemetry` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.ApplicationInsights
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.ApplicationInsights
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.ApplicationInsights" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.ApplicationInsights;

var builder = services.AddHealthChecks();

builder.AddApplicationInsightsAvailability("<name>", options =>
{
    options.ConnectionString = "<connection-string>";
    options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
    ...
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Azure Application Insights Availability

The health check sends one custom event named `HealthCheck` directly to the ingestion endpoint of the connection string and evaluates the answer. It does not use or flush the telemetry pipeline of your application.

| Result | Reason |
| --- | --- |
| `Healthy` | The endpoint accepted the event, or answered with status code 401 or 403. |
| `Degraded` | Same as `Healthy`, but the answer took longer than `Timeout`. |
| `Unhealthy` | The endpoint is unreachable, did not accept the event, or answered with any other status code. Examples are an invalid instrumentation key (400), throttling (429) and an exceeded quota (439). |

> [!NOTE]
> Accepted events are stored in the monitored resource and count towards its ingestion volume. Every check writes one event, so a check every ten seconds writes 8,640 events per day and instance. You can set a longer interval with the `Period` of the health check registration. To exclude the events from queries, filter by the property `source` with the value `NetEvolve.HealthChecks`.

> [!IMPORTANT]
> The request is sent without authentication. Resources that require Microsoft Entra authentication reject it with status code 401 or 403. For those resources, the check proves only that the endpoint is reachable, not that telemetry is accepted.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.ApplicationInsights` and add the health check to the service collection.

```csharp
using NetEvolve.HealthChecks.Azure.ApplicationInsights;
```

Depending on the configuration approach, you can use two different approaches.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health checks. The tags `azure`, `applicationinsights`, and `telemetry` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first approach is to use the configuration-based method. Therefore, you have to add the configuration section `HealthChecks:ApplicationInsightsAvailability` to your `appsettings.json` file.

```csharp
var builder = services.AddHealthChecks();

builder.AddApplicationInsightsAvailability("<name>");
```

The configuration looks like this:

```json
{
  ..., // other configuration
  "HealthChecks": {
    "ApplicationInsightsAvailability": {
      "<name>": {
        "ConnectionString": "<connection-string>", // required
        "Mode": "<mode>", // required, to specify the client creation mode, either `ConnectionString`, `InstrumentationKey`, or `ServiceProvider`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based

The second approach is to use the options-based method. Therefore, you have to create an instance of `ApplicationInsightsAvailabilityOptions` and provide the configuration.

```csharp
var builder = services.AddHealthChecks();

builder.AddApplicationInsightsAvailability("<name>", options =>
{
    options.ConnectionString = "<connection-string>";
    options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
    ...
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Client Creation Modes

The health check supports different modes for determining the connection string. In the modes `ConnectionString` and `InstrumentationKey`, you can change it with `ConfigureConfiguration`, other settings of the `TelemetryConfiguration` have no effect:

#### ConnectionString

Use this mode when you have an Application Insights connection string.

```csharp
builder.AddApplicationInsightsAvailability("<name>", options =>
{
    options.Mode = ApplicationInsightsClientCreationMode.ConnectionString;
    options.ConnectionString = "InstrumentationKey=12345678-1234-1234-1234-123456789abc;IngestionEndpoint=https://westus-0.in.applicationinsights.azure.com/";
});
```

**Configuration:**

```json
{
  "HealthChecks": {
    "ApplicationInsightsAvailability": {
      "<name>": {
        "Mode": "ConnectionString",
        "ConnectionString": "InstrumentationKey=12345678-1234-1234-1234-123456789abc;IngestionEndpoint=https://westus-0.in.applicationinsights.azure.com/"
      }
    }
  }
}
```

#### InstrumentationKey

Use this mode when you have an Application Insights instrumentation key.

```csharp
builder.AddApplicationInsightsAvailability("<name>", options =>
{
    options.Mode = ApplicationInsightsClientCreationMode.InstrumentationKey;
    options.InstrumentationKey = "12345678-1234-1234-1234-123456789abc";
});
```

**Configuration:**

```json
{
  "HealthChecks": {
    "ApplicationInsightsAvailability": {
      "<name>": {
        "Mode": "InstrumentationKey",
        "InstrumentationKey": "12345678-1234-1234-1234-123456789abc"
      }
    }
  }
}
```

#### ServiceProvider

Use this mode when you have already registered a `TelemetryClient` in the service provider (e.g., using `AddApplicationInsightsTelemetry()`). Set `KeyedService` if it is registered with a service key.

```csharp
// First register Application Insights, requires the package Microsoft.ApplicationInsights.AspNetCore
builder.Services.AddApplicationInsightsTelemetry();

// Then add the health check
builder.AddApplicationInsightsAvailability("<name>", options =>
{
    options.Mode = ApplicationInsightsClientCreationMode.ServiceProvider;
});
```

**Configuration:**

```json
{
  "HealthChecks": {
    "ApplicationInsightsAvailability": {
      "<name>": {
        "Mode": "ServiceProvider"
      }
    }
  }
}
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddApplicationInsightsAvailability("<name>", options => ..., "custom", "azure");
```

## Requirements

- .NET 10.0 or higher
- `Microsoft.ApplicationInsights`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Azure**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/) - Contains HealthChecks for various Azure services.
- [**NetEvolve.HealthChecks.Azure.AppConfiguration**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/) - Contains HealthChecks for Azure App Configuration, based on the nuget package `Azure.Data.AppConfiguration`.
- [**NetEvolve.HealthChecks.Azure.Blobs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/) - Contains HealthChecks for Azure Blob Storage.
- [**NetEvolve.HealthChecks.Azure.CosmosDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/) - Contains HealthChecks for Azure Cosmos DB.
- [**NetEvolve.HealthChecks.Azure.DigitalTwin**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/) - Contains HealthChecks for Azure Digital Twins.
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
