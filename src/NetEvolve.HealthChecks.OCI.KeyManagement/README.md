# NetEvolve.HealthChecks.OCI.KeyManagement

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.OCI.KeyManagement?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.KeyManagement?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for [Oracle Cloud Infrastructure Key Management](https://docs.oracle.com/en-us/iaas/), based on the [OCI.DotNetSDK.Keymanagement](https://www.nuget.org/packages/OCI.DotNetSDK.Keymanagement/) package.

## Features

- Liveness check based on [`OCI.DotNetSDK.Keymanagement`](https://www.nuget.org/packages/OCI.DotNetSDK.Keymanagement/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `keymanagement`, `oci` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.OCI.KeyManagement
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.OCI.KeyManagement
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.OCI.KeyManagement" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.OCI.KeyManagement;

var builder = services.AddHealthChecks();

builder.AddOCIKeyManagement("<name>", options =>
{
    options.KeyId = "<key-ocid>"; // required
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

## Usage

### Oracle Cloud Infrastructure Key Management Liveness

The health check is a liveness check. It reads the metadata of the configured key. The key is not used for cryptographic operations.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the key does not exist, cannot be accessed or is not enabled, the health check will return `Unhealthy`.
Every check sends exactly one request. A retry configuration of the registered client does not apply to it.

:warning: Every check counts against the limit for management read operations. Oracle might throttle requests if a tenancy exceeds 10 of these operations per second, and a throttled check is reported as `Unhealthy`. Use a longer probe interval if you have many replicas or keys.

### Usage

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.OCI.KeyManagement;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `KmsManagementClient` that is registered in the service collection. Its endpoint must be the management endpoint of the vault that contains the key.

## Configuration

### Usage

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `keymanagement` and `oci` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddOCIKeyManagement("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "OCI:KeyManagement": {
      "<name>": {
        "KeyId": "<key-ocid>", // required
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

builder.AddOCIKeyManagement("<name>", options =>
{
    options.KeyId = "<key-ocid>"; // required
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddOCIKeyManagement("<name>", options => ..., "oci");
```

## Requirements

- .NET 10.0 or higher
- `OCI.DotNetSDK.Keymanagement`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.OCI**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI/) - Contains HealthChecks for various Oracle Cloud Infrastructure (OCI) services.
- [**NetEvolve.HealthChecks.OCI.Functions**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/) - Contains HealthChecks for Oracle Cloud Infrastructure Functions, based on the nuget package `OCI.DotNetSDK.Functions`.
- [**NetEvolve.HealthChecks.OCI.NoSQL**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.NoSQL/) - Contains HealthChecks for Oracle Cloud Infrastructure NoSQL Database, based on the nuget package `OCI.DotNetSDK.Nosql`.
- [**NetEvolve.HealthChecks.OCI.Notifications**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Notifications/) - Contains HealthChecks for Oracle Cloud Infrastructure Notifications, based on the nuget package `OCI.DotNetSDK.Ons`.
- [**NetEvolve.HealthChecks.OCI.ObjectStorage**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ObjectStorage/) - Contains HealthChecks for Oracle Cloud Infrastructure Object Storage, based on the nuget package `OCI.DotNetSDK.Objectstorage`.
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
