# NetEvolve.HealthChecks.Azure

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This bundle package provides health checks for various Azure services. For specific information about the health checks, please refer to the documentation of the individual packages.

## Features

- Bundles the health check packages for Azure services, one package reference is enough
- Every health check is configurable from code, `appsettings.json`, or any configuration provider
- Several instances of a health check can be registered under different names

## Supported Azure Services

- [Azure App Configuration](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/)
- [Azure Application Insights](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/)
- [Azure Blob Storage](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/)
- [Azure Container Registry](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ContainerRegistry/)
- [Azure CosmosDB](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/)
- [Azure Data Lake Storage](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DataLake/)
- [Azure Digital Twins](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/)
- [Azure Event Hubs](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.EventHubs/)
- [Azure Files](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/)
- [Azure IoT Hub](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.IotHub/)
- [Azure Key Vault](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.KeyVault/)
- [Azure Kusto](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Kusto/)
- [Azure Monitor Logs](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.MonitorLogs/)
- [Azure Search](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Search/)
- [Azure Service Bus](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ServiceBus/)
- [Azure Storage Queues](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/)
- [Azure Table Storage](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Tables/)

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure" />
```

## Quick Start

This package has no registration method of its own. Register each health check with the extension method of the individual package, its documentation contains the examples.

## Requirements

- .NET 10.0 or higher

## Related Packages

- [**NetEvolve.HealthChecks.Azure.AppConfiguration**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/) - Contains HealthChecks for Azure App Configuration, based on the nuget package `Azure.Data.AppConfiguration`.
- [**NetEvolve.HealthChecks.Azure.ApplicationInsights**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/) - Contains HealthChecks for Azure Application Insights.
- [**NetEvolve.HealthChecks.Azure.Blobs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/) - Contains HealthChecks for Azure Blob Storage.
- [**NetEvolve.HealthChecks.Azure.ContainerRegistry**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ContainerRegistry/) - Contains HealthChecks for Azure Container Registry.
- [**NetEvolve.HealthChecks.Azure.CosmosDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/) - Contains HealthChecks for Azure Cosmos DB.
- [**NetEvolve.HealthChecks.Azure.DataLake**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DataLake/) - Contains HealthChecks for Azure Data Lake Storage.
- [**NetEvolve.HealthChecks.Azure.DigitalTwin**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/) - Contains HealthChecks for Azure Digital Twins.
- [**NetEvolve.HealthChecks.Azure.EventHubs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.EventHubs/) - Contains HealthChecks for Azure Event Hubs.
- [**NetEvolve.HealthChecks.Azure.Files**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/) - Contains HealthChecks for Azure Files.
- [**NetEvolve.HealthChecks.Azure.IotHub**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.IotHub/) - Contains HealthChecks for Azure IoT Hub.
- [**NetEvolve.HealthChecks.Azure.KeyVault**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.KeyVault/) - Contains HealthChecks for Azure Key Vault.
- [**NetEvolve.HealthChecks.Azure.Kusto**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Kusto/) - Contains HealthChecks for Azure Kusto.
- [**NetEvolve.HealthChecks.Azure.MonitorLogs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.MonitorLogs/) - Contains HealthChecks for Azure Monitor Logs.
- [**NetEvolve.HealthChecks.Azure.Queues**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/) - Contains HealthChecks for Azure Queue Storage.
- [**NetEvolve.HealthChecks.Azure.Search**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Search/) - Contains HealthChecks for Azure AI Search.
- [**NetEvolve.HealthChecks.Azure.ServiceBus**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ServiceBus/) - Contains HealthChecks for Azure Service Bus.
- [**NetEvolve.HealthChecks.Azure.Tables**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Tables/) - Contains HealthChecks for Azure Table Storage.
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
