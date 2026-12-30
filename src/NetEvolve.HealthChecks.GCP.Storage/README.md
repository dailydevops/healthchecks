# NetEvolve.HealthChecks.GCP.Storage

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.GCP.Storage?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Storage/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.GCP.Storage?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.GCP.Storage/)

This package contains a health check for [Google Cloud Storage](https://cloud.google.com/storage), based on the [Google.Cloud.Storage.V1](https://www.nuget.org/packages/Google.Cloud.Storage.V1/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.GCP.Storage
```

## Health Check - Google Cloud Storage Liveness
The health check is a liveness check. It reads the metadata of the configured bucket. No object is listed or read.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the bucket does not exist or cannot be accessed, the health check will return `Unhealthy`.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.GCP.Storage;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `StorageClient` that is registered in the service collection. It needs the permission `storage.buckets.get`.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `storage` and `gcp` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddCloudStorage("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "GCP:Storage": {
      "<name>": {
        "BucketName": "<bucket-name>", // required
        "KeyedService": "<key>", // optional, used when multiple clients are registered
        "Timeout": 100 // optional, timeout in milliseconds, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based
The second approach is to use the builder based approach. This approach is recommended if you only have one instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddCloudStorage("<name>", options =>
{
    options.BucketName = "<bucket-name>"; // required
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddCloudStorage("<name>", options => ..., "gcp");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
