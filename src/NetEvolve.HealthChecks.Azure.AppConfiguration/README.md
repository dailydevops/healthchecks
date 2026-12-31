# NetEvolve.HealthChecks.Azure.AppConfiguration

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.AppConfiguration?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.AppConfiguration?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.AppConfiguration/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for [Azure App Configuration](https://learn.microsoft.com/azure/azure-app-configuration/), based on the [Azure.Data.AppConfiguration](https://www.nuget.org/packages/Azure.Data.AppConfiguration/) package.

## Features

- Liveness check based on [`Azure.Data.AppConfiguration`](https://www.nuget.org/packages/Azure.Data.AppConfiguration/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `azure`, `appconfiguration` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.AppConfiguration
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.AppConfiguration
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.AppConfiguration" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.AppConfiguration;

var builder = services.AddHealthChecks();

builder.AddAzureAppConfiguration("<name>", options =>
{
    options.Key = "<key>"; // required
    options.Label = "<label>"; // optional, by default the setting without a label is requested
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

## Usage

### Azure App Configuration Liveness

The health check is a liveness check. It requests a single configuration setting. The value of the setting is never part of the result.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the setting does not exist or the store cannot be accessed, the health check will return `Unhealthy`.

:warning: Every execution sends a request that counts against the [request quota](https://learn.microsoft.com/azure/azure-app-configuration/faq#are-there-any-limits-on-the-number-of-requests-made-to-app-configuration) of the store. A store in the Free tier allows 1,000 requests per day and then rejects all requests until midnight UTC, including those of your application. Use a longer interval for such a store and take the number of instances into account. For health check publishers, set `HealthCheckRegistration.Period`. For external probes that call a health endpoint, change the interval of the caller.

### Usage

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Azure.AppConfiguration;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `ConfigurationClient` that is registered in the service collection.

## Configuration

### Usage

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `azure` and `appconfiguration` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureAppConfiguration("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureAppConfiguration": {
      "<name>": {
        "Key": "<key>", // required
        "Label": "<label>", // optional, by default the setting without a label is requested
        "KeyedService": "<key>", // optional, used when multiple clients are registered
        "Timeout": 100 // optional, timeout in milliseconds, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddAzureAppConfiguration("<name>", options =>
{
    options.Key = "<key>"; // required
    options.Label = "<label>"; // optional, by default the setting without a label is requested
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddAzureAppConfiguration("<name>", options => ..., "appconfiguration");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Data.AppConfiguration`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.Azure**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure/) - Contains HealthChecks for various Azure services.
- [**NetEvolve.HealthChecks.Azure.ApplicationInsights**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.ApplicationInsights/) - Contains HealthChecks for Azure Application Insights.
- [**NetEvolve.HealthChecks.Azure.Blobs**](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.Blobs/) - Contains HealthChecks for Azure Blob Storage.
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
