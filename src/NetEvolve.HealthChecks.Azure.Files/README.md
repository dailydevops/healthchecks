# NetEvolve.HealthChecks.Azure.Files

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Files?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Files?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure Files, based on the [Azure.Storage.Files.Shares](https://www.nuget.org/packages/Azure.Storage.Files.Shares/) package. The main purpose is to check that the file share is reachable and that the client can connect to it.

## Features

- Liveness check based on [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/), [`Azure.Storage.Files.Shares`](https://www.nuget.org/packages/Azure.Storage.Files.Shares/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `storage`, `azure`, `files` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.Files
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.Files
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.Files" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.Files;

var builder = services.AddHealthChecks();

builder.AddFileShareAvailability("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.ServiceUri = new Uri("https://<account>.file.core.windows.net");
    options.ShareName = "<share-name>";
    options.Timeout = 100;
});
```

## Usage

### Azure Files Availability

The health check is a liveness check. It reads the properties of the file share. If the file share needs longer than the configured timeout to respond, the health check will return `Degraded`. If the file share is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Files` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Files;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `storage`, `azure` and `files` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureFileShare` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddFileShareAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureFileShare": {
      "<name>": {
        "Mode": "DefaultAzureCredentials", // required
        "ServiceUri": "https://<account>.file.core.windows.net", // required
        "ShareName": "<share-name>", // required
        "Timeout": 100 // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to provide the configuration of the `FileShareAvailableOptions`.
```csharp
var builder = services.AddHealthChecks();

builder.AddFileShareAvailability("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.ServiceUri = new Uri("https://<account>.file.core.windows.net");
    options.ShareName = "<share-name>";
    options.Timeout = 100;
});
```

### Client creation modes

- `ServiceProvider`: Retrieves the `ShareServiceClient` from the service provider, optionally as a keyed service (`KeyedService`).
- `DefaultAzureCredentials`: Uses the registered `TokenCredential`, or the `DefaultAzureCredential`. Requires `ServiceUri`.
- `ConnectionString`: Requires `ConnectionString`.
- `SharedKey`: Requires `ServiceUri`, `AccountName` and `AccountKey`.
- `AzureSasCredential`: Requires `ServiceUri` including the SAS token.

:warning: With `DefaultAzureCredentials` the requests are sent with the token intent `Backup`, unless `ConfigureClientOptions` sets another one. The identity needs a role that allows reading the share.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddFileShareAvailability("<name>", options => ..., "azure");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Identity`, `Azure.Storage.Files.Shares`, installed as a dependency of this package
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
