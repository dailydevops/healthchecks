# NetEvolve.HealthChecks.OCI

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.OCI?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This bundle package provides health checks for various Oracle Cloud Infrastructure (OCI) services. For specific information about the health checks, please refer to the documentation of the individual packages.

## Features

- Bundles the health check packages for OCI services, one package reference is enough
- Every health check is configurable from code, `appsettings.json`, or any configuration provider
- Several instances of a health check can be registered under different names

## Supported OCI Services

- [Container Registry](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ContainerRegistry/)
- [Functions](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/)
- [Key Management](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/)
- [NoSQL Database](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.NoSQL/)
- [Notifications](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Notifications/)
- [Object Storage](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ObjectStorage/)
- [Queue](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Queue/)
- [Vault Secrets](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Secrets/)
- [Streaming](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Streaming/)

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.OCI
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.OCI
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.OCI" />
```

## Quick Start

This package has no registration method of its own. Register each health check with the extension method of the individual package, its documentation contains the examples.

## Requirements

- .NET 10.0 or higher

## Related Packages

- [**NetEvolve.HealthChecks.OCI.ContainerRegistry**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ContainerRegistry/) - Contains HealthChecks for Oracle Cloud Infrastructure Container Registry, based on the nuget package `OCI.DotNetSDK.Artifacts`.
- [**NetEvolve.HealthChecks.OCI.Functions**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Functions/) - Contains HealthChecks for Oracle Cloud Infrastructure Functions, based on the nuget package `OCI.DotNetSDK.Functions`.
- [**NetEvolve.HealthChecks.OCI.KeyManagement**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/) - Contains HealthChecks for Oracle Cloud Infrastructure Key Management, based on the nuget package `OCI.DotNetSDK.Keymanagement`.
- [**NetEvolve.HealthChecks.OCI.NoSQL**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.NoSQL/) - Contains HealthChecks for Oracle Cloud Infrastructure NoSQL Database, based on the nuget package `OCI.DotNetSDK.Nosql`.
- [**NetEvolve.HealthChecks.OCI.Notifications**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Notifications/) - Contains HealthChecks for Oracle Cloud Infrastructure Notifications, based on the nuget package `OCI.DotNetSDK.Ons`.
- [**NetEvolve.HealthChecks.OCI.ObjectStorage**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.ObjectStorage/) - Contains HealthChecks for Oracle Cloud Infrastructure Object Storage, based on the nuget package `OCI.DotNetSDK.Objectstorage`.
- [**NetEvolve.HealthChecks.OCI.Queue**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Queue/) - Contains HealthChecks for Oracle Cloud Infrastructure Queue, based on the nuget package `OCI.DotNetSDK.Queue`.
- [**NetEvolve.HealthChecks.OCI.Secrets**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Secrets/) - Contains HealthChecks for Oracle Cloud Infrastructure Vault Secrets, based on the nuget package `OCI.DotNetSDK.Vault`.
- [**NetEvolve.HealthChecks.OCI.Streaming**](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.Streaming/) - Contains HealthChecks for Oracle Cloud Infrastructure Streaming, based on the nuget package `OCI.DotNetSDK.Streaming`.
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
