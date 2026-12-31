# NetEvolve.HealthChecks.Azure.Blobs

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Blobs?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Blobs?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/)

This package provides a health check for Azure Blobs, based on the [Azure.Storage.Blobs](https://www.nuget.org/packages/Azure.Storage.Blobs/) package. The main purpose is to check that the Azure Blob Service and the Storage Container is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.Blobs
```

## Health Check - Azure Blob Container Availability
The health check is a liveness check. It will check that the Azure Blob Service and the Storage Container is reachable and that the client can connect to it. If the service or the container needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service or the container is not reachable, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Blobs` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Blobs;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Client creation
In the mode `ServiceProvider`, the health check uses the `BlobServiceClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key. In the mode `AzureSasCredential`, `ServiceUri` must contain the SAS token.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `storage` and `blob` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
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

### Variant 2: Options based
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

## Health Check - Azure Blob Service Availability
The health check is a liveness check. It lists the containers of the storage account to check that the Azure Blob Service is reachable. It does not check a specific container. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

The parameters are the same as for the container.

### Variant 1: Configuration based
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

### Variant 2: Options based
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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddBlobContainerAvailability("<name>", options => ..., "azure");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
