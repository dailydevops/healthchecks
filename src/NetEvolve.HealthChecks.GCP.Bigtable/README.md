# NetEvolve.HealthChecks.GCP.Bigtable

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.GCP.Bigtable?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Bigtable?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Google Cloud Platform Bigtable, based on the [Google.Cloud.Bigtable.Admin.V2](https://www.nuget.org/packages/Google.Cloud.Bigtable.Admin.V2/) package. The main purpose is to check if the Bigtable database is available and accessible.

## Features

- Liveness check based on [`Google.Cloud.Bigtable.Admin.V2`](https://www.nuget.org/packages/Google.Cloud.Bigtable.Admin.V2/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `bigtable`, `gcp` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.GCP.Bigtable
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.GCP.Bigtable
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.GCP.Bigtable" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.GCP.Bigtable;

var builder = services.AddHealthChecks();

builder.AddBigtable("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.ProjectName = "<project-id>"; // required
    options.InstanceId = "<instance-id>"; // required
});
```

## Usage

### Bigtable Liveness

The health check is a liveness check. It lists the tables of the configured Bigtable instance.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`. An empty list of tables is a valid answer.

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.GCP.Bigtable;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `BigtableTableAdminClient` that is registered in the service collection.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `bigtable` and `gcp` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Project and instance

The health check lists the tables of one Bigtable instance. It needs the ID of the Google Cloud project (`ProjectName`) and the ID of the instance (`InstanceId`). Both values are required.

:warning: **Breaking change:** Earlier versions had no `InstanceId` option and passed `ProjectName` to Bigtable unchanged. If you set `ProjectName` to a full instance name, split the value. For example, `projects/my-project/instances/my-instance` becomes `my-project` for `ProjectName` and `my-instance` for `InstanceId`.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple Bigtable instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddBigtable("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "GCP": {
      "Bigtable": {
        "<name>": {
          "KeyedService": "<key>", // optional, used when multiple clients are registered
          "Timeout": 100, // optional, default is 100 milliseconds
          "ProjectName": "<project-id>", // required
          "InstanceId": "<instance-id>" // required
        }
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one Bigtable instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddBigtable("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, default is 100 milliseconds
    options.ProjectName = "<project-id>"; // required
    options.InstanceId = "<instance-id>"; // required
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddBigtable("<name>", options => ..., "bigtable", "gcp");
```

## Requirements

- .NET 10.0 or higher
- `Google.Cloud.Bigtable.Admin.V2`, installed as a dependency of this package
- Network or file access from your application to the checked service

## Related Packages

- [**NetEvolve.HealthChecks.GCP**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP/) - Contains HealthChecks for various GCP services.
- [**NetEvolve.HealthChecks.GCP.BigQuery**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.BigQuery/) - Contains HealthChecks for Google Cloud Platform BigQuery, based on the nuget package `Google.Cloud.BigQuery.V2`.
- [**NetEvolve.HealthChecks.GCP.Firestore**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Firestore/) - Contains HealthChecks for Google Cloud Platform Firestore, based on the nuget package `Google.Cloud.Firestore`.
- [**NetEvolve.HealthChecks.GCP.PubSub**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.PubSub/) - Contains HealthChecks for Google Cloud Platform Pub/Sub, based on the nuget package `Google.Cloud.PubSub.V1`.
- [**NetEvolve.HealthChecks.GCP.SecretManager**](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.SecretManager/) - Contains HealthChecks for Google Cloud Secret Manager, based on the nuget package `Google.Cloud.SecretManager.V1`.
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
