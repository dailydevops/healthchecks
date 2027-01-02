# NetEvolve.HealthChecks.Dns

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Dns?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Dns/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Dns?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Dns/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for the resolution of host names (DNS), based on the .NET base class library.
The health check verifies that a host name resolves, and optionally that it resolves to expected addresses.

## Features

- Liveness check without an additional client library
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Dns
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Dns
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Dns" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Dns;

var builder = services.AddHealthChecks();

builder.AddDns("<name>", options =>
{
    options.HostName = "<host-name>"; // required
    options.ExpectedAddresses.Add("<ip-address>"); // optional
    options.Timeout = 1000; // optional, timeout in milliseconds, default is 1000 milliseconds
});
```

## Usage

### DNS Liveness

The health check is a liveness check. It resolves the configured host name with the resolver of the operating system.
If the resolution needs longer than the configured timeout, the health check will return `Degraded`.
If the host name cannot be resolved or has no address, the health check will return `Unhealthy`.
If `ExpectedAddresses` contains addresses and the host name does not resolve to each of them, the health check will return `Unhealthy`. The host name may resolve to more addresses.

The operating system may cache answers, so a healthy result does not show that the DNS server answered this request.

After adding the package, you need to import the namespace and add the health check to the health check builder.

```csharp
using NetEvolve.HealthChecks.Dns;
```

Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `dns` and `network` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple host names to check.

```csharp
var builder = services.AddHealthChecks();

builder.AddDns("<name>");
```

The configuration looks like this:

```json
{
  ..., // other configuration
  "HealthChecks": {
    "Dns": {
      "<name>": {
        "HostName": "<host-name>", // required
        "ExpectedAddresses": ["<ip-address>"], // optional, IPv4 or IPv6 addresses
        "Timeout": 1000 // optional, timeout in milliseconds, default is 1000 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one host name to check or dynamic programmatic values.

```csharp
var builder = services.AddHealthChecks();

builder.AddDns("<name>", options =>
{
    options.HostName = "<host-name>"; // required
    options.ExpectedAddresses.Add("<ip-address>"); // optional, IPv4 or IPv6 address
    options.Timeout = 1000; // optional, timeout in milliseconds, default is 1000 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddDns("<name>", options => ..., "network", "custom");
```

## Requirements

- .NET 10.0 or higher
- A resolver of the operating system that can reach a DNS server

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
