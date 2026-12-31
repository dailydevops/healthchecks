# NetEvolve.HealthChecks.Azure.Search

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Search?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Search/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Search?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Search/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure AI Search (formerly Azure Cognitive Search), based on the [Azure.Search.Documents](https://www.nuget.org/packages/Azure.Search.Documents/) package. The main purpose is to check that the Azure Search service and a specific search index is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/), [`Azure.Search.Documents`](https://www.nuget.org/packages/Azure.Search.Documents/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `search`, `azure`, `cognitive` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.Search
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.Search
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.Search" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.Search;

var builder = services.AddHealthChecks();

builder.AddAzureSearch("<name>", options =>
{
    options.ServiceUri = new Uri("https://your-search-service.search.windows.net");
    options.IndexName = "<index-name>";
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    ...
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Azure Search Index Availability

The health check is a liveness check. It will check that the Azure AI Search service and the specified search index is reachable and that the client can connect to it. If the service or the index needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service or the index is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Search` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Search;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Azure Search Index Availability

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `search`, `azure` and `cognitive` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureSearchIndex` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureSearch("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureSearchIndex": {
      "<name>": {
        "ServiceUri": "https://your-search-service.search.windows.net", // required, not used when Mode is ServiceProvider
        "IndexName": "<index-name>", // required, not used when Mode is ServiceProvider
        "Mode": "DefaultAzureCredentials", // required, one of the client creation modes below
        "ApiKey": "<api-key>", // optional, required when Mode is AzureKeyCredential
        ..., // other configuration
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `SearchAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureSearch("<name>", options =>
{
    options.ServiceUri = new Uri("https://your-search-service.search.windows.net");
    options.IndexName = "<index-name>";
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    ...
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Configuration

#### Client Creation Modes

The package supports three different modes to create the `SearchClient`:

- **ServiceProvider**: Retrieves the client from the service provider. This requires registering `SearchClient` in the dependency injection container.
- **DefaultAzureCredentials**: Creates a client using Azure Default Credentials. This is recommended for production environments and supports managed identities.
- **AzureKeyCredential**: Creates a client using an API key. This is useful for development and testing scenarios.

#### Mode: ServiceProvider

When using the `ServiceProvider` mode, you need to register the `SearchClient` in the service collection. The health check uses the index of this client, `IndexName` is not required:

```csharp
// Register SearchClient
services.AddSingleton(sp => 
    new SearchClient(
        new Uri("https://your-search-service.search.windows.net"),
        "your-index-name",
        new DefaultAzureCredential()));

// Add health check
services
    .AddHealthChecks()
    .AddAzureSearch(
        "SearchIndex",
        options =>
        {
            options.Mode = ClientCreationMode.ServiceProvider;
        });
```

You can also use keyed services for multiple search clients:

```csharp
// Register keyed SearchClient
services.AddKeyedSingleton("MySearchClient", (sp, key) => 
    new SearchClient(
        new Uri("https://your-search-service.search.windows.net"),
        "your-index-name",
        new DefaultAzureCredential()));

// Add health check with keyed service
services
    .AddHealthChecks()
    .AddAzureSearch(
        "SearchIndex",
        options =>
        {
            options.Mode = ClientCreationMode.ServiceProvider;
            options.KeyedService = "MySearchClient";
        });
```

#### Mode: DefaultAzureCredentials

When using the `DefaultAzureCredentials` mode, the health check will create a `SearchClient` using the `DefaultAzureCredential`:

```csharp
services
    .AddHealthChecks()
    .AddAzureSearch(
        "SearchIndex",
        options =>
        {
            options.ServiceUri = new Uri("https://your-search-service.search.windows.net");
            options.IndexName = "your-index-name";
            options.Mode = ClientCreationMode.DefaultAzureCredentials;
        });
```

#### Mode: AzureKeyCredential

When using the `AzureKeyCredential` mode, the health check will create a `SearchClient` using the provided API key:

```csharp
services
    .AddHealthChecks()
    .AddAzureSearch(
        "SearchIndex",
        options =>
        {
            options.ServiceUri = new Uri("https://your-search-service.search.windows.net");
            options.IndexName = "your-index-name";
            options.ApiKey = "your-api-key";
            options.Mode = ClientCreationMode.AzureKeyCredential;
        });
```

#### Advanced Configuration

You can configure the `SearchClientOptions` by providing a configuration action:

```csharp
services
    .AddHealthChecks()
    .AddAzureSearch(
        "SearchIndex",
        options =>
        {
            options.ServiceUri = new Uri("https://your-search-service.search.windows.net");
            options.IndexName = "your-index-name";
            options.Mode = ClientCreationMode.DefaultAzureCredentials;
            options.ConfigureClientOptions = clientOptions =>
            {
                clientOptions.Retry.MaxRetries = 3;
                clientOptions.Retry.Delay = TimeSpan.FromSeconds(1);
            };
        });
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureSearch("<name>", options => ..., "azure");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Identity`, `Azure.Search.Documents`, installed as a dependency of this package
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
