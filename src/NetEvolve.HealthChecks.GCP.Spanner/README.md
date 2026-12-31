# NetEvolve.HealthChecks.GCP.Spanner

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.GCP.Spanner?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Spanner/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Spanner?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Spanner/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for [Google Cloud Spanner](https://cloud.google.com/spanner) databases, based on the [Google.Cloud.Spanner.Data](https://www.nuget.org/packages/Google.Cloud.Spanner.Data/) package.
The main purpose is to check if the Spanner database is available and if the database is online.

## Features

- Liveness check based on [`Google.Cloud.Spanner.Data`](https://www.nuget.org/packages/Google.Cloud.Spanner.Data/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `spanner`, `gcp`, `database` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.GCP.Spanner
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.GCP.Spanner
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.GCP.Spanner" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.GCP.Spanner;

var builder = services.AddHealthChecks();

builder.AddSpanner("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

## Usage

### Spanner Liveness

The health check is a liveness check. It checks if the Spanner database is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.GCP.Spanner` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.GCP.Spanner;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `spanner`, `gcp` and `database` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Spanner instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSpanner("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "GCP": {
      "Spanner": {
        "<name>": {
          "ConnectionString": "<connection string>",
          "Timeout": 100 // optional, timeout in milliseconds, default is 100 milliseconds
        }
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one Spanner instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddSpanner("<name>", options =>
{
    options.ConnectionString = "<connection string>";
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSpanner("<name>", options => ..., "spanner", "database");
```

## Requirements

- .NET 10.0 or higher
- `Google.Cloud.Spanner.Data`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.GCP**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP/) - Contains HealthChecks for various GCP services.
- [**NetEvolve.HealthChecks.GCP.BigQuery**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.BigQuery/) - Contains HealthChecks for Google Cloud Platform BigQuery, based on the nuget package `Google.Cloud.BigQuery.V2`.
- [**NetEvolve.HealthChecks.GCP.Bigtable**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/) - Contains HealthChecks for Google Cloud Platform Bigtable, based on the nuget package `Google.Cloud.Bigtable.Admin.V2`.
- [**NetEvolve.HealthChecks.GCP.Firestore**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Firestore/) - Contains HealthChecks for Google Cloud Platform Firestore, based on the nuget package `Google.Cloud.Firestore`.
- [**NetEvolve.HealthChecks.GCP.PubSub**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/) - Contains HealthChecks for Google Cloud Platform Pub/Sub, based on the nuget package `Google.Cloud.PubSub.V1`.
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
