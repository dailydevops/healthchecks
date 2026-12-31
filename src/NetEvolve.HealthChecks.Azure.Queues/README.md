# NetEvolve.HealthChecks.Azure.Queues

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Queues?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Queues?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure Queues, based on the [Azure.Storage.Queues](https://www.nuget.org/packages/Azure.Storage.Queues/) package. The main purpose is to check that the Azure Queue Service is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/), [`Azure.Storage.Queues`](https://www.nuget.org/packages/Azure.Storage.Queues/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `storage`, `azure`, `queue` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.Queues
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.Queues
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.Queues" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.Queues;

var builder = services.AddHealthChecks();

builder.AddQueueClientAvailability("<name>", options =>
{
    options.Mode = QueueClientCreationMode.ConnectionString; // required
    options.ConnectionString = "<connection-string>"; // required when `Mode` is `ConnectionString`
    options.QueueName = "<queue-name>"; // required
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Azure Queue Client Availability

The health check is a liveness check. It will check that the Azure Queue Service is reachable and that the queue exists. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable or the queue does not exist, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Queues` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Queues;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Azure Queue Service Availability

The health check is a liveness check. It lists the queues of the storage account to check that the Azure Queue Service is reachable. It does not check a specific queue. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The parameters are the same as for the queue.

## Configuration

### Azure Queue Client Availability

#### Client creation

In the mode `ServiceProvider`, the health check uses the `QueueServiceClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key. In the mode `AzureSasCredential`, `ServiceUri` must contain the SAS token.

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `storage` and `queue` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureQueueClient` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddQueueClientAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureQueueClient": {
      "<name>": {
        "Mode": "<client-creation-mode>", // required, either `ServiceProvider`, `DefaultAzureCredentials`, `ConnectionString`, `SharedKey` or `AzureSasCredential`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "ConnectionString": "<connection-string>", // required when `Mode` is `ConnectionString`
        "ServiceUri": "<service-uri>", // required when `Mode` is `DefaultAzureCredentials`, `SharedKey` or `AzureSasCredential`
        "AccountName": "<account-name>", // required when `Mode` is `SharedKey`
        "AccountKey": "<account-key>", // required when `Mode` is `SharedKey`
        "QueueName": "<queue-name>", // required
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `QueueClientAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddQueueClientAvailability("<name>", options =>
{
    options.Mode = QueueClientCreationMode.ConnectionString; // required
    options.ConnectionString = "<connection-string>"; // required when `Mode` is `ConnectionString`
    options.QueueName = "<queue-name>"; // required
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Azure Queue Service Availability

#### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureQueueService` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddQueueServiceAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureQueueService": {
      "<name>": {
        "Mode": "<client-creation-mode>", // required, either `ServiceProvider`, `DefaultAzureCredentials`, `ConnectionString`, `SharedKey` or `AzureSasCredential`
        "KeyedService": "<key>", // optional, only used when `Mode` is `ServiceProvider`, when multiple clients are registered
        "ConnectionString": "<connection-string>", // required when `Mode` is `ConnectionString`
        "ServiceUri": "<service-uri>", // required when `Mode` is `DefaultAzureCredentials`, `SharedKey` or `AzureSasCredential`
        "AccountName": "<account-name>", // required when `Mode` is `SharedKey`
        "AccountKey": "<account-key>", // required when `Mode` is `SharedKey`
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `QueueServiceAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddQueueServiceAvailability("<name>", options =>
{
    options.Mode = QueueClientCreationMode.ConnectionString; // required
    options.ConnectionString = "<connection-string>"; // required when `Mode` is `ConnectionString`
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddQueueClientAvailability("<name>", options => ..., "azure");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Identity`, `Azure.Storage.Queues`, installed as a dependency of this package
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
