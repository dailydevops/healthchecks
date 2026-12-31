# NetEvolve.HealthChecks

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains additional health checks for the [Microsoft.Extensions.Diagnostics.HealthChecks](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.HealthChecks/) package.
Primarily for testing the healthiness of the own application, like application service is started or stopped.

## Features

- Liveness check which always reports `Healthy`, as a ping for your application
- Readiness check which follows the lifetime events of the host
- No configuration required

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks" />
```

## Quick Start

```csharp
var builder = services.AddHealthChecks();
builder.AddApplicationHealthy();
```

## Usage

### Application Healthy

This health check is providing always a `Healthy` status. It can be used to check if the application is running, like a ping.

This healthcheck does not require any configuration, it will automatically registered as `ApplicationHealthy` health check.

```csharp
var builder = services.AddHealthChecks();
builder.AddApplicationHealthy();
```

### Application Ready

This health check is used to check the readiness of the application. It returns `Unhealthy` until the `IHostApplicationLifetime` triggers the `ApplicationStarted` event, then it returns `Healthy`. It returns `Healthy` until the `IHostApplicationLifetime` triggers the `ApplicationStopping` event, after which it returns `Unhealthy`.

This healthcheck does not require any configuration, it will automatically registered as `ApplicationReady` health check.

```csharp
var builder = services.AddHealthChecks();
builder.AddApplicationReady();
```

## Configuration

### Application Ready

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddApplicationReady("readiness");
```

## Requirements

- .NET 10.0 or higher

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
