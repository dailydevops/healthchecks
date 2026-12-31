# NetEvolve.HealthChecks.Apache.Kafka

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.Kafka?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Kafka?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Apache Kafka, based on the [Confluent.Kafka](https://www.nuget.org/packages/Confluent.Kafka/) package.
The main purpose is to check that the Kafka cluster is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Confluent.Kafka`](https://www.nuget.org/packages/Confluent.Kafka/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `kafka`, `messaging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Apache.Kafka
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Apache.Kafka
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Apache.Kafka" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Apache.Kafka;

using Confluent.Kafka;

var builder = services.AddHealthChecks();

builder.AddKafka("<name>", options =>
{
    options.Configuration = new ProducerConfig { BootstrapServers = "<bootstrap-servers>" }; // required when `Mode` is `Create`
    options.Mode = ProducerHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Topic = "<topic>"; // required
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Apache Kafka Liveness

The health check is a liveness check. It will check that the Kafka cluster is reachable and that the client can connect to it.
If the cluster needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the cluster is not reachable, the health check will return `Unhealthy`.

Every execution of the health check writes a message with the key and the value `HealthCheck` to the configured topic and needs its delivery report as confirmation.
- The client needs write permission for the topic.
- Use a dedicated topic with a short retention. Otherwise, the consumers of the topic receive these messages.
- With `Mode` set to `Create`, the health check creates its own producer from `Configuration`, which is required in this mode. Delivery reports are always enabled for the producer of the health check, regardless of `EnableDeliveryReports`. Unless `MessageTimeoutMs` is configured, an undelivered message is discarded after 30 seconds, or after the configured timeout if that is longer. With a timeout of `-1`, the default of the client applies.
- With `Mode` set to `ServiceProvider`, which is the default, the health check uses the `IProducer<string, string>` that is registered in the service collection, and ignores `Configuration`. The registered producer must have delivery reports enabled, which is the default of `Confluent.Kafka`. Otherwise, the health check always returns `Unhealthy`. While the cluster is not reachable, every execution leaves a message in the queue of this producer until its `message.timeout.ms` has elapsed, which is 5 minutes by default.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.Kafka` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.Kafka;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `kafka` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Kafka` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddKafka("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Kafka": {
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

The second approach is to use the builder based approach. This approach is recommended if you only have one Kafka instance to check or dynamic programmatic values.
```csharp
using Confluent.Kafka;

var builder = services.AddHealthChecks();

builder.AddKafka("<name>", options =>
{
    options.Configuration = new ProducerConfig { BootstrapServers = "<bootstrap-servers>" }; // required when `Mode` is `Create`
    options.Mode = ProducerHandleMode.Create; // optional, default is `ServiceProvider`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Topic = "<topic>"; // required
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddKafka("<name>", options => ..., "kafka");
```

## Requirements

- .NET 10.0 or higher
- `Confluent.Kafka`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Apache.ActiveMq**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/) - Contains HealthChecks for Apache ActiveMq, based on the NuGet package `Apache.NMS.ActiveMQ`.
- [**NetEvolve.HealthChecks.Apache.Pulsar**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/) - Contains HealthChecks for Pulsar, based on the nuget package `DotPulsar`.
- [**NetEvolve.HealthChecks.Apache.RocketMQ**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.RocketMQ/) - Contains HealthChecks for Apache RocketMQ, based on the NuGet package `RocketMQ.Client`.
- [**NetEvolve.HealthChecks.Apache.Solr**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Solr/) - Contains HealthChecks for Apache Solr, based on the NuGet package `SolrNet.Core`.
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
