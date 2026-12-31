# NetEvolve.HealthChecks.Apache.RocketMQ

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.RocketMQ?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.RocketMQ/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.RocketMQ?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.RocketMQ/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Apache RocketMQ, based on the [RocketMQ.Client](https://www.nuget.org/packages/RocketMQ.Client/) package.
The main purpose is to check that the RocketMQ broker is reachable and that the client can connect to it.

## Features

- Liveness check based on [`RocketMQ.Client`](https://www.nuget.org/packages/RocketMQ.Client/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `rocketmq`, `messaging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Apache.RocketMQ
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Apache.RocketMQ
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Apache.RocketMQ" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Apache.RocketMQ;

var builder = services.AddHealthChecks();

builder.AddRocketMQ("<name>", options =>
{
        options.Endpoint = "<endpoint>"; // required, the gRPC endpoint of the RocketMQ proxy (not the NameServer), e.g. "127.0.0.1:8081"
        options.Topic = "<topic>"; // required, the topic to send health check messages to
        options.AccessKey = "<access-key>"; // optional, default is null, must be set together with AccessSecret
        options.AccessSecret = "<access-secret>"; // optional, default is null, must be set together with AccessKey
        options.EnableSsl = true; // optional, default is true
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Apache RocketMQ Liveness

The health check is a liveness check. It will check that the RocketMQ broker is reachable and that the client can connect to it.
If the broker needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the broker is not reachable, the health check will return `Unhealthy`.

Every execution of the health check sends a message to the configured topic. Use a dedicated topic, otherwise its consumers receive these messages.

If the producer cannot be created, for example because the proxy is not reachable or the topic does not exist, the health check retries the creation after 30 seconds at the earliest. Until then, it returns `Unhealthy` without a new attempt, so a recovery can be detected with this delay.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.RocketMQ` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.RocketMQ;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `rocketmq` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:RocketMQ` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddRocketMQ("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "RocketMQ": {
            "<name>": {
                "Endpoint": "<endpoint>", // required, the gRPC endpoint of the RocketMQ proxy (not the NameServer), e.g. "127.0.0.1:8081"
                "Topic": "<topic>", // required, the topic to send health check messages to
                "AccessKey": "<access-key>", // optional, default is null, must be set together with AccessSecret
                "AccessSecret": "<access-secret>", // optional, default is null, must be set together with AccessKey
                "EnableSsl": "<true|false>", // optional, default is true
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one RocketMQ instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddRocketMQ("<name>", options =>
{
        options.Endpoint = "<endpoint>"; // required, the gRPC endpoint of the RocketMQ proxy (not the NameServer), e.g. "127.0.0.1:8081"
        options.Topic = "<topic>"; // required, the topic to send health check messages to
        options.AccessKey = "<access-key>"; // optional, default is null, must be set together with AccessSecret
        options.AccessSecret = "<access-secret>"; // optional, default is null, must be set together with AccessKey
        options.EnableSsl = true; // optional, default is true
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddRocketMQ("<name>", options => ..., "rocketmq");
```

## Requirements

- .NET 10.0 or higher
- `RocketMQ.Client`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Apache.ActiveMq**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/) - Contains HealthChecks for Apache ActiveMq, based on the NuGet package `Apache.NMS.ActiveMQ`.
- [**NetEvolve.HealthChecks.Apache.Kafka**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/) - Contains HealthChecks for Apache Kafka, based on the NuGet package `Confluent.Kafka`.
- [**NetEvolve.HealthChecks.Apache.Pulsar**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Pulsar/) - Contains HealthChecks for Pulsar, based on the nuget package `DotPulsar`.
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
