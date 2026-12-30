# NetEvolve.HealthChecks.Minio

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Minio?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Minio/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Minio?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Minio/)

This package provides a health check for Minio, based on the [Minio](https://www.nuget.org/packages/Minio/) package.
The main purpose is to check that the Minio service is reachable and that the client can connect to it.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Minio
```

## Health Check - Minio Liveness
The health check is a liveness check. It checks if the Minio Server is available and if the bucket exists.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

### Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Minio;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `IMinioClient` that is registered in the service collection. Set `KeyedService` if it is registered with a service key.
```csharp
services.AddSingleton<IMinioClient>(_ => new MinioClient()
    .WithEndpoint("<endpoint>")
    .WithCredentials("<access-key>", "<secret-key>")
    .Build());

// or with a service key
services.AddKeyedSingleton<IMinioClient>("<key>", (_, _) => new MinioClient()
    .WithEndpoint("<endpoint>")
    .WithCredentials("<access-key>", "<secret-key>")
    .Build());
```

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration-based approach.
- `tags`: The tags for the health check. The tags `minio`, `s3` and `storage` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration-based
The first one is to use the configuration-based approach. This approach is recommended if you have multiple Minio instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddMinio("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Minio": {
      "<name>": {
        "KeyedService": "<key>", // optional, must be given if you want to access a keyed service
        "BucketName": "<bucket-name>", // required
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder-based
The second approach is to use the builder-based approach. This approach is recommended if you only have one Minio instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddMinio("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.BucketName = "<bucket-name>"; // required
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddMinio("<name>", options => ..., "minio", "object-storage");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
