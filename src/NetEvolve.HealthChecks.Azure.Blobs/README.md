# NetEvolve.HealthChecks.Azure.Blobs

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Blobs?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Blobs?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure Blobs, based on the [Azure.Storage.Blobs](https://www.nuget.org/packages/Azure.Storage.Blobs/) package. The main purpose is to check that the Azure Blob Service and the Storage Container is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/), [`Azure.Storage.Blobs`](https://www.nuget.org/packages/Azure.Storage.Blobs/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `storage`, `azure`, `blob` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.Blobs
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.Blobs
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.Blobs" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.Blobs;

var builder = services.AddHealthChecks();

builder.AddBlobContainerAvailability("<name>", options =>
{
    options.Mode = BlobClientCreationMode.ConnectionString; // required
    options.ConnectionString = "<connection-string>"; // required when `Mode` is `ConnectionString`
    options.ContainerName = "<container-name>"; // required
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Azure Blob Container Availability

The health check is a liveness check. It will check that the Azure Blob Service and the Storage Container is reachable and that the client can connect to it. If the service or the container needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service or the container is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Blobs` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Blobs;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Azure Blob Service Availability

The health check is a liveness check. It lists the containers of the storage account to check that the Azure Blob Service is reachable. It does not check a specific container. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The parameters are the same as for the container.

## Configuration

### Azure Blob Container Availability

#### Client creation

In the mode `ServiceProvider`, the health check uses the `BlobServiceClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key. In the mode `AzureSasCredential`, `ServiceUri` must contain the SAS token.

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `storage` and `blob` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureBlobContainer` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddBlobContainerAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureBlobContainer": {
      "<name>": {
        "Mode": "<client-creation-mode>", // required, either `ServiceProvider`, `DefaultAzureCredentials`, `ConnectionString`, `SharedKey` or `AzureSasCredential`
        "ConnectionString": "<connection-string>", // required when `Mode` is `ConnectionString`
        "ServiceUri": "<service-uri>", // required when `Mode` is `DefaultAzureCredentials`, `SharedKey` or `AzureSasCredential`
        "AccountName": "<account-name>", // required when `Mode` is `SharedKey`
        "AccountKey": "<account-key>", // required when `Mode` is `SharedKey`
        "ContainerName": "<container-name>", // required
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `BlobContainerAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddBlobContainerAvailability("<name>", options =>
{
    options.Mode = BlobClientCreationMode.ConnectionString; // required
    options.ConnectionString = "<connection-string>"; // required when `Mode` is `ConnectionString`
    options.ContainerName = "<container-name>"; // required
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Azure Blob Service Availability

#### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureBlob` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddBlobServiceAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureBlob": {
      "<name>": {
        "Mode": "<client-creation-mode>", // required, either `ServiceProvider`, `DefaultAzureCredentials`, `ConnectionString`, `SharedKey` or `AzureSasCredential`
        "ConnectionString": "<connection-string>", // required when `Mode` is `ConnectionString`
        "ServiceUri": "<service-uri>", // required when `Mode` is `DefaultAzureCredentials`, `SharedKey` or `AzureSasCredential`
        "AccountName": "<account-name>", // required when `Mode` is `SharedKey`
        "AccountKey": "<account-key>", // required when `Mode` is `SharedKey`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `BlobServiceAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddBlobServiceAvailability("<name>", options =>
{
    options.Mode = BlobClientCreationMode.ConnectionString; // required
    options.ConnectionString = "<connection-string>"; // required when `Mode` is `ConnectionString`
    options.KeyedService = "<key>"; // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddBlobContainerAvailability("<name>", options => ..., "azure");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Identity`, `Azure.Storage.Blobs`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Azure**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/) - Contains HealthChecks for various Azure services.
- [**NetEvolve.HealthChecks.Azure.AppConfiguration**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/) - Contains HealthChecks for Azure App Configuration, based on the nuget package `Azure.Data.AppConfiguration`.
- [**NetEvolve.HealthChecks.Azure.ApplicationInsights**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/) - Contains HealthChecks for Azure Application Insights.
- [**NetEvolve.HealthChecks.Azure.CosmosDB**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/) - Contains HealthChecks for Azure Cosmos DB.
- [**NetEvolve.HealthChecks.Azure.DigitalTwin**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.DigitalTwin/) - Contains HealthChecks for Azure Digital Twins.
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
