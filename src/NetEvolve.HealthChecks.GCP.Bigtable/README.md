# NetEvolve.HealthChecks.GCP.Bigtable

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.GCP.Bigtable?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Bigtable?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Bigtable/)

This package provides a health check for Google Cloud Platform Bigtable, based on the [Google.Cloud.Bigtable.Admin.V2](https://www.nuget.org/packages/Google.Cloud.Bigtable.Admin.V2/) package. The main purpose is to check if the Bigtable database is available and accessible.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.GCP.Bigtable
```

## Health Check - Bigtable Liveness
The health check is a liveness check. It lists the tables of the configured Bigtable instance.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`. An empty list of tables is a valid answer.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.GCP.Bigtable;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `BigtableTableAdminClient` that is registered in the service collection.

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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddBigtable("<name>", options => ..., "bigtable", "gcp");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
