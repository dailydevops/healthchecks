# NetEvolve.HealthChecks.Vault

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Vault?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Vault/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Vault?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Vault/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for [HashiCorp Vault](https://www.vaultproject.io/), based on the [VaultSharp](https://www.nuget.org/packages/VaultSharp/) package.

## Features

- Liveness check based on [`VaultSharp`](https://www.nuget.org/packages/VaultSharp/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `vault`, `secrets` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Vault
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Vault
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Vault" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Vault;

var builder = services.AddHealthChecks();

builder.AddVault("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

## Usage

### HashiCorp Vault Liveness

The health check is a liveness check. It reads the health status of the Vault server. No secret is read, and the token of the client does not need any permission.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the server is unreachable, sealed or not initialized, the health check will return `Unhealthy`. A standby node is `Healthy`.

If the client uses an authentication method with a login, for example AppRole, Kubernetes or UserPass, the client logs in before the first request. This login counts toward the timeout.
If the login fails, the health check will return `Unhealthy`, and the next check logs in again. Vault counts these attempts, so wrong credentials can lock the user if the user lockout is enabled.

### Usage

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Vault;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `IVaultClient` that is registered in the service collection.

## Configuration

### Usage

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `vault` and `secrets` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddVault("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Vault": {
      "<name>": {
        "KeyedService": "<key>", // optional, used when multiple clients are registered
        "Timeout": 100 // optional, timeout in milliseconds, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddVault("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddVault("<name>", options => ..., "secrets");
```

## Requirements

- .NET 10.0 or higher
- `VaultSharp`, installed as a dependency of this package
- Network or file access from your application to the checked service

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
