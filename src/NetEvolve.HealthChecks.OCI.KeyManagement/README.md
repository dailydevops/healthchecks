# NetEvolve.HealthChecks.OCI.KeyManagement

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.OCI.KeyManagement?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.OCI.KeyManagement?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.OCI.KeyManagement/)

This package contains a health check for [Oracle Cloud Infrastructure Key Management](https://docs.oracle.com/en-us/iaas/), based on the [OCI.DotNetSDK.Keymanagement](https://www.nuget.org/packages/OCI.DotNetSDK.Keymanagement/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.OCI.KeyManagement
```

## Health Check - Oracle Cloud Infrastructure Key Management Liveness
The health check is a liveness check. It reads the metadata of the configured key. The key is not used for cryptographic operations.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the key does not exist, cannot be accessed or is not enabled, the health check will return `Unhealthy`.
Every check sends exactly one request. A retry configuration of the registered client does not apply to it.

:warning: Every check counts against the limit for management read operations. Oracle might throttle requests if a tenancy exceeds 10 of these operations per second, and a throttled check is reported as `Unhealthy`. Use a longer probe interval if you have many replicas or keys.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.OCI.KeyManagement;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `KmsManagementClient` that is registered in the service collection. Its endpoint must be the management endpoint of the vault that contains the key.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `keymanagement` and `oci` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddOCIKeyManagement("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "OCI:KeyManagement": {
      "<name>": {
        "KeyId": "<key-ocid>", // required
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

builder.AddOCIKeyManagement("<name>", options =>
{
    options.KeyId = "<key-ocid>"; // required
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddOCIKeyManagement("<name>", options => ..., "oci");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
