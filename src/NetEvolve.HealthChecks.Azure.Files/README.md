# NetEvolve.HealthChecks.Azure.Files

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.Files?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.Files?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Files/)

This package provides a health check for Azure Files, based on the [Azure.Storage.Files.Shares](https://www.nuget.org/packages/Azure.Storage.Files.Shares/) package. The main purpose is to check that the file share is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Azure.Files
```

## Health Check - Azure Files Availability
The health check is a liveness check. It reads the properties of the file share. If the file share needs longer than the configured timeout to respond, the health check will return `Degraded`. If the file share is not reachable, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.Files` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.Files;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddFileShareAvailability("<name>", options => ..., "azure");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
