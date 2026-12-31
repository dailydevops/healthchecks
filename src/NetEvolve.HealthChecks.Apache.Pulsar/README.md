# NetEvolve.HealthChecks.Apache.Pulsar

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.Pulsar?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.Pulsar?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Apache Pulsar, based on the [DotPulsar](https://www.nuget.org/packages/DotPulsar/) package. The main purpose is to check that the Pulsar service is reachable and that the client can connect to it.

## Features

- Liveness check based on [`DotPulsar`](https://www.nuget.org/packages/DotPulsar/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `pulsar`, `messaging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Apache.Pulsar
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Apache.Pulsar
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Apache.Pulsar" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Apache.Pulsar;

var builder = services.AddHealthChecks();

builder.AddPulsar("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        options.Topic = "<topic>"; // optional, default is "persistent://public/default/healthcheck"
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Pulsar Service Availability

The health check is a liveness check. It will check that the Pulsar service is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The health check asks the broker for the last message id of a topic. No message is read or written. The client therefore needs the permission to consume from the configured topic, and the topic must exist or the broker must allow its automatic creation.

The client retries while the broker is unreachable. The health check stops waiting 10 seconds after the configured timeout and returns `Unhealthy`. With a timeout of `-1`, it waits until the broker answers or the probe is canceled.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.Pulsar` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.Pulsar;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `pulsar` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Pulsar` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddPulsar("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "Pulsar": {
            "<name>": {
                "KeyedService": "<name>", // optional, must be given if you want to access a keyed service
                "Topic": "<topic>", // optional, default is "persistent://public/default/healthcheck"
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `PulsarOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddPulsar("<name>", options =>
{
        options.KeyedService = "<name>"; // optional, must be given if you want to access a keyed service
        options.Topic = "<topic>"; // optional, default is "persistent://public/default/healthcheck"
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddPulsar("<name>", options => ..., "pulsar");
```

## Requirements

- .NET 10.0 or higher
- `DotPulsar`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Apache.ActiveMq**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/) - Contains HealthChecks for Apache ActiveMq, based on the NuGet package `Apache.NMS.ActiveMQ`.
- [**NetEvolve.HealthChecks.Apache.Kafka**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/) - Contains HealthChecks for Apache Kafka, based on the NuGet package `Confluent.Kafka`.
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
