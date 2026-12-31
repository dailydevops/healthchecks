# NetEvolve.HealthChecks.Azure.CosmosDB

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.CosmosDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.CosmosDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.CosmosDB/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure Cosmos DB, based on the [Microsoft.Azure.Cosmos](https://www.nuget.org/packages/Microsoft.Azure.Cosmos/) package. The main purpose is to check that the Azure Cosmos DB account is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/), [`Microsoft.Azure.Cosmos`](https://www.nuget.org/packages/Microsoft.Azure.Cosmos/), [`Newtonsoft.Json`](https://www.nuget.org/packages/Newtonsoft.Json/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `azure`, `cosmosdb`, `nosql` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.CosmosDB
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.CosmosDB
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.CosmosDB" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.CosmosDB;

var builder = services.AddHealthChecks();

builder.AddCosmosDbAvailability("<name>", options =>
{
    options.ConnectionString = "<connection-string>";
    options.Mode = CosmosDbClientCreationMode.ConnectionString;
    ...
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Azure Cosmos DB Availability

The health check is a liveness check. It will check that the Azure Cosmos DB account is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.CosmosDB` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.CosmosDB;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

In the mode `ServiceProvider`, the health check uses the `CosmosClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.

## Configuration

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

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddCosmosDbAvailability("<name>", options => ..., "azure", "database");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Identity`, `Microsoft.Azure.Cosmos`, `Newtonsoft.Json`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Azure**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/) - Contains HealthChecks for various Azure services.
- [**NetEvolve.HealthChecks.Azure.AppConfiguration**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/) - Contains HealthChecks for Azure App Configuration, based on the nuget package `Azure.Data.AppConfiguration`.
- [**NetEvolve.HealthChecks.Azure.ApplicationInsights**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/) - Contains HealthChecks for Azure Application Insights.
- [**NetEvolve.HealthChecks.Azure.Blobs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/) - Contains HealthChecks for Azure Blob Storage.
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
