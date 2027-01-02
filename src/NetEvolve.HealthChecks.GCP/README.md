# NetEvolve.HealthChecks.GCP

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.GCP?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This bundle package provides health checks for various GCP (Google Cloud Platform) services. For specific information about the health checks, please refer to the documentation of the individual packages.

## Features

- Bundles the health check packages for GCP services, one package reference is enough
- Every health check is configurable from code, `appsettings.json`, or any configuration provider
- Several instances of a health check can be registered under different names

## Supported GCP Services

- [Google Cloud Artifact Registry](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.ArtifactRegistry/)
- [Google Cloud BigQuery](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.BigQuery/)
- [Google Cloud Bigtable](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/)
- [Google Cloud Firestore](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Firestore/)
- [Google Cloud Pub/Sub](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/)
- [Google Cloud Secret Manager](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.SecretManager/)
- [Google Cloud Spanner](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Spanner/)
- [Google Cloud Storage](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Storage/)

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.GCP
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.GCP
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.GCP" />
```

## Quick Start

This package has no registration method of its own. Register each health check with the extension method of the individual package, its documentation contains the examples.

## Requirements

- .NET 10.0 or higher

## Related Packages

- [**NetEvolve.HealthChecks.GCP.ArtifactRegistry**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.ArtifactRegistry/) - Contains HealthChecks for Google Cloud Artifact Registry, based on the nuget package `Google.Cloud.ArtifactRegistry.V1`.
- [**NetEvolve.HealthChecks.GCP.BigQuery**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.BigQuery/) - Contains HealthChecks for Google Cloud Platform BigQuery, based on the nuget package `Google.Cloud.BigQuery.V2`.
- [**NetEvolve.HealthChecks.GCP.Bigtable**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/) - Contains HealthChecks for Google Cloud Platform Bigtable, based on the nuget package `Google.Cloud.Bigtable.Admin.V2`.
- [**NetEvolve.HealthChecks.GCP.Firestore**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Firestore/) - Contains HealthChecks for Google Cloud Platform Firestore, based on the nuget package `Google.Cloud.Firestore`.
- [**NetEvolve.HealthChecks.GCP.PubSub**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/) - Contains HealthChecks for Google Cloud Platform Pub/Sub, based on the nuget package `Google.Cloud.PubSub.V1`.
- [**NetEvolve.HealthChecks.GCP.SecretManager**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.SecretManager/) - Contains HealthChecks for Google Cloud Secret Manager, based on the nuget package `Google.Cloud.SecretManager.V1`.
- [**NetEvolve.HealthChecks.GCP.Spanner**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Spanner/) - Contains HealthChecks for Google Cloud Spanner, based on the nuget package `Google.Cloud.Spanner.Data`.
- [**NetEvolve.HealthChecks.GCP.Storage**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Storage/) - Contains HealthChecks for Google Cloud Storage, based on the nuget package `Google.Cloud.Storage.V1`.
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
