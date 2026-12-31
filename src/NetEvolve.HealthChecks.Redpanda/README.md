# NetEvolve.HealthChecks.Redpanda

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Redpanda?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redpanda/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Redpanda?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Redpanda/)

This package provides a health check for Redpanda, based on the [Confluent.Kafka](https://www.nuget.org/packages/Confluent.Kafka/) package. This is a temporary measure; if a dedicated Redpanda client is provided in the future, we will use it immediately.
The main purpose is to check that the Redpanda cluster is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Redpanda
```

## Health Check - Redpanda Liveness
The health check is a liveness check. It will check that the Redpanda cluster is reachable and that the client can connect to it.
If the cluster needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the cluster is not reachable, the health check will return `Unhealthy`.

Every execution of the health check writes a message with the key and the value `HealthCheck` to the configured topic and needs its delivery report as confirmation.
- The client needs write permission for the topic.
- Use a dedicated topic with a short retention. Otherwise, the consumers of the topic receive these messages.
- With `Mode` set to `Create`, the health check creates its own producer from `Configuration`, which is required in this mode. Delivery reports are always enabled for the producer of the health check, regardless of `EnableDeliveryReports`. Unless `MessageTimeoutMs` is configured, an undelivered message is discarded after 30 seconds, or after the configured timeout if that is longer. With a timeout of `-1`, the default of the client applies.
- With `Mode` set to `ServiceProvider`, which is the default, the health check uses the `IProducer<string, string>` that is registered in the service collection, and ignores `Configuration`. The registered producer must have delivery reports enabled, which is the default of `Confluent.Kafka`. Otherwise, the health check always returns `Unhealthy`. While the cluster is not reachable, every execution leaves a message in the queue of this producer until its `message.timeout.ms` has elapsed, which is 5 minutes by default.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Redpanda` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Redpanda;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `redpanda` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Redpanda` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddRedpanda("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Redpanda": {
      "<name>": {
        "Configuration": {
          "BootstrapServers": "<bootstrap-servers>", // required when `Mode` is `Create`
          ... // other configuration
        },
        "Mode": "Create", // optional, default is `ServiceProvider`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "Topic": "<topic>", // required
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one Redpanda instance to check or dynamic programmatic values.
```csharp
using Confluent.Kafka;

var builder = services.AddHealthChecks();

builder.AddRedpanda("<name>", options =>
{
    options.Configuration = new ProducerConfig { BootstrapServers = "<bootstrap-servers>" }; // required when `Mode` is `Create`
    options.Mode = ProducerHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Topic = "<topic>"; // required
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddRedpanda("<name>", options => ..., "redpanda");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
