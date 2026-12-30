# NetEvolve.HealthChecks.Azure.CosmosDB

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.CosmosDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.CosmosDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/)

This package provides a health check for Azure Cosmos DB, based on the [Microsoft.Azure.Cosmos](https://www.nuget.org/packages/Microsoft.Azure.Cosmos/) package. The main purpose is to check that the Azure Cosmos DB account is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.CosmosDB
```

## Health Check - Azure Cosmos DB Availability
The health check is a liveness check. It will check that the Azure Cosmos DB account is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.CosmosDB` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.CosmosDB;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

In the mode `ServiceProvider`, the health check uses the `CosmosClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `cosmosdb` and `nosql` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureCosmosDb` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddCosmosDbAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureCosmosDb": {
      "<name>": {
        "ConnectionString": "<connection-string>", // required for ConnectionString mode
        "AccountEndpoint": "<account-endpoint>", // required for DefaultAzureCredentials or AccountKey mode
        "AccountKey": "<account-key>", // required for AccountKey mode
        "DatabaseId": "<database-id>", // optional, if you want to check a specific database
        "KeyedService": "<key>", // optional, only used for ServiceProvider mode, when multiple clients are registered
        "Mode": "ConnectionString", // required, one of: ServiceProvider, ConnectionString, DefaultAzureCredentials, AccountKey
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based
The second one is to use the options based approach. Therefore, you have to create an instance of `CosmosDbAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddCosmosDbAvailability("<name>", options =>
{
    options.ConnectionString = "<connection-string>";
    options.Mode = CosmosDbClientCreationMode.ConnectionString;
    ...
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddCosmosDbAvailability("<name>", options => ..., "azure", "database");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
