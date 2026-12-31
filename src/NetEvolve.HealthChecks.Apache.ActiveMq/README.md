# NetEvolve.HealthChecks.Apache.ActiveMq

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Apache.ActiveMq?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Apache.ActiveMq?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.ActiveMq/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Apache ActiveMQ, based on the [Apache.NMS.ActiveMQ](https://www.nuget.org/packages/Apache.NMS.ActiveMQ/) package.
The main purpose is to check that the ActiveMQ broker is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Apache.NMS.ActiveMQ`](https://www.nuget.org/packages/Apache.NMS.ActiveMQ/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `activemq`, `messaging` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Apache.ActiveMq
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Apache.ActiveMq
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Apache.ActiveMq" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Apache.ActiveMq;

var builder = services.AddHealthChecks();

builder.AddActiveMq("<name>", options =>
{
        options.BrokerAddress = "<broker-uri>"; // required
        options.Username = "<username>"; // optional, default is null
        options.Password = "<password>"; // optional, default is null
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Apache ActiveMQ Liveness

The health check is a liveness check. It will check that the ActiveMQ broker is reachable and that the client can connect to it.
If the broker needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the broker is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Apache.ActiveMq` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Apache.ActiveMq;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `activemq` and `messaging` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:ActiveMq` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddActiveMq("<name>");
```

The configuration looks like this:
```json
{
    ..., // other configuration
    "HealthChecks": {
        "ActiveMq": {
            "<name>": {
                "BrokerAddress": "<broker-uri>", // required
                "Username": "<username>", // optional, default is null
                "Password": "<password>", // optional, default is null
                "Timeout": "<timeout>" // optional, default is 100 milliseconds
            }
        }
    }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one ActiveMQ instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddActiveMq("<name>", options =>
{
        options.BrokerAddress = "<broker-uri>"; // required
        options.Username = "<username>"; // optional, default is null
        options.Password = "<password>"; // optional, default is null
        options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddActiveMq("<name>", options => ..., "activemq");
```

## Requirements

- .NET 10.0 or higher
- `Apache.NMS.ActiveMQ`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Apache.Kafka**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Apache.Kafka/) - Contains HealthChecks for Apache Kafka, based on the NuGet package `Confluent.Kafka`.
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
