# NetEvolve.HealthChecks.Azure.ApplicationInsights

[![Nuget](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)
[![Nuget](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.ApplicationInsights?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)

This package provides health checks for Azure Application Insights, allowing you to monitor the availability and connectivity of your telemetry tracking.

:bulb: This package is available for .NET 6.0 and later.

## Installation

To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.

```powershell
dotnet add package NetEvolve.HealthChecks.Azure.ApplicationInsights
```

## Health Check - Azure Application Insights Availability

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

### Usage

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.ApplicationInsights` and add the health check to the service collection.

```csharp
using NetEvolve.HealthChecks.Azure.ApplicationInsights;
```

Depending on the configuration approach, you can use two different approaches.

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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddApplicationInsightsAvailability("<name>", options => ..., "custom", "azure");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
