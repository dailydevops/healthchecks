# NetEvolve.HealthChecks.Azure.ContainerRegistry

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.ContainerRegistry?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ContainerRegistry/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.ContainerRegistry?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ContainerRegistry/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure Container Registry, based on the [Azure.Containers.ContainerRegistry](https://www.nuget.org/packages/Azure.Containers.ContainerRegistry/) package. The main purpose is to check that the registry is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Azure.Containers.ContainerRegistry`](https://www.nuget.org/packages/Azure.Containers.ContainerRegistry/), [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `azure`, `containerregistry`, `containers` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.ContainerRegistry
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.ContainerRegistry
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.ContainerRegistry" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.ContainerRegistry;

var builder = services.AddHealthChecks();

builder.AddAzureContainerRegistry("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.ServiceUri = new Uri("https://<registry>.azurecr.io");
    options.Timeout = 100;
});
```

## Usage

### Azure Container Registry Availability

The health check is a liveness check. It requests the first page of the repository names. A registry without repositories is healthy. If the registry needs longer than the configured timeout to respond, the health check will return `Degraded`. If the registry is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.ContainerRegistry` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.ContainerRegistry;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `containerregistry` and `containers` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureContainerRegistry` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureContainerRegistry("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureContainerRegistry": {
      "<name>": {
        "Mode": "DefaultAzureCredentials", // required
        "ServiceUri": "https://<registry>.azurecr.io", // required
        "Timeout": 100 // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to provide the configuration of the `ContainerRegistryAvailableOptions`.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureContainerRegistry("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.ServiceUri = new Uri("https://<registry>.azurecr.io");
    options.Timeout = 100;
});
```

### Client creation modes

- `ServiceProvider`: Retrieves the `ContainerRegistryClient` from the service provider, optionally as a keyed service (`KeyedService`).
- `DefaultAzureCredentials`: Uses the registered `TokenCredential`, or the `DefaultAzureCredential`. Requires `ServiceUri`.

The identity needs the permission to list the repositories of the registry. That is the role `Container Registry Repository Catalog Lister` for a registry in the mode "RBAC Registry + ABAC Repository Permissions", and the role `AcrPull` for a registry in the mode "RBAC Registry Permissions".

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureContainerRegistry("<name>", options => ..., "azure");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Containers.ContainerRegistry`, `Azure.Identity`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Azure**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/) - Contains HealthChecks for various Azure services.
- [**NetEvolve.HealthChecks.Azure.AppConfiguration**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/) - Contains HealthChecks for Azure App Configuration, based on the nuget package `Azure.Data.AppConfiguration`.
- [**NetEvolve.HealthChecks.Azure.ApplicationInsights**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/) - Contains HealthChecks for Azure Application Insights.
- [**NetEvolve.HealthChecks.Azure.Blobs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/) - Contains HealthChecks for Azure Blob Storage.
- [**NetEvolve.HealthChecks.Azure.CosmosDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/) - Contains HealthChecks for Azure Cosmos DB.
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
