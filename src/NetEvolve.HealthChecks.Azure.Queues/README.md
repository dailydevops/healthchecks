# NetEvolve.HealthChecks.Azure.Queues

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Queues?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Queues?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Queues/)

This package provides a health check for Azure Queues, based on the [Azure.Storage.Queues](https://www.nuget.org/packages/Azure.Storage.Queues/) package. The main purpose is to check that the Azure Queue Service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.Queues
```

## Health Check - Azure Queue Client Availability
The health check is a liveness check. It will check that the Azure Queue Service is reachable and that the queue exists. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable or the queue does not exist, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Queues` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Queues;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Client creation
In the mode `ServiceProvider`, the health check uses the `QueueServiceClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key. In the mode `AzureSasCredential`, `ServiceUri` must contain the SAS token.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `storage` and `queue` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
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

### Variant 2: Options based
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

## Health Check - Azure Queue Service Availability
The health check is a liveness check. It lists the queues of the storage account to check that the Azure Queue Service is reachable. It does not check a specific queue. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The parameters are the same as for the queue.

### Variant 1: Configuration based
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

### Variant 2: Options based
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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddQueueClientAvailability("<name>", options => ..., "azure");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
