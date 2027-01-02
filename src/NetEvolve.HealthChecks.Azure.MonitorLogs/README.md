# NetEvolve.HealthChecks.Azure.MonitorLogs

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.MonitorLogs?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.MonitorLogs/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.MonitorLogs?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.MonitorLogs/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Azure Monitor Logs, based on the [Azure.Monitor.Query.Logs](https://www.nuget.org/packages/Azure.Monitor.Query.Logs/) package. The main purpose is to check that a Log Analytics workspace is reachable and that the client can query it.

## Features

- Liveness check based on [`Azure.Monitor.Query.Logs`](https://www.nuget.org/packages/Azure.Monitor.Query.Logs/), [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `azure`, `monitor`, `logs` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.MonitorLogs
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.MonitorLogs
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.MonitorLogs" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.MonitorLogs;

var builder = services.AddHealthChecks();

builder.AddAzureMonitorLogs("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.WorkspaceId = "<workspace-id>";
    options.Timeout = 100;
});
```

## Usage

### Azure Monitor Logs Availability

The health check is a liveness check. It runs the query `print 1` against the configured workspace. The query reads no table, so the result does not depend on the content of the workspace. If the workspace needs longer than the configured timeout to respond, the health check will return `Degraded`. If the workspace is not reachable or does not exist, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.MonitorLogs` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.MonitorLogs;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure`, `monitor` and `logs` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureMonitorLogs` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureMonitorLogs("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureMonitorLogs": {
      "<name>": {
        "Mode": "DefaultAzureCredentials", // required
        "WorkspaceId": "<workspace-id>", // required
        "ServiceUri": "<service-uri>", // optional, default is the endpoint of the Azure public cloud
        "Timeout": 100 // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to provide the configuration of the `MonitorLogsAvailableOptions`.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureMonitorLogs("<name>", options =>
{
    options.Mode = ClientCreationMode.DefaultAzureCredentials;
    options.WorkspaceId = "<workspace-id>";
    options.Timeout = 100;
});
```

### Client creation modes

- `ServiceProvider`: Retrieves the `LogsQueryClient` from the service provider, optionally as a keyed service (`KeyedService`).
- `DefaultAzureCredentials`: Uses the registered `TokenCredential`, or the `DefaultAzureCredential`. `ServiceUri` is optional. Without it, the client uses the endpoint of the Azure public cloud. For another cloud, set `ServiceUri` and set the audience in `ConfigureClientOptions`.

The identity needs the permission `Microsoft.OperationalInsights/workspaces/query/read` on the workspace, for example with the role `Log Analytics Data Reader`.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureMonitorLogs("<name>", options => ..., "azure");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Monitor.Query.Logs`, `Azure.Identity`, installed as a dependency of this package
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
