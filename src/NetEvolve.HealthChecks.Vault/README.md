# NetEvolve.HealthChecks.Vault

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Vault?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Vault/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Vault?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Vault/)

This package contains a health check for [HashiCorp Vault](https://www.vaultproject.io/), based on the [VaultSharp](https://www.nuget.org/packages/VaultSharp/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Vault
```

## Health Check - HashiCorp Vault Liveness
The health check is a liveness check. It reads the health status of the Vault server. No secret is read, and the token of the client does not need any permission.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the server is unreachable, sealed or not initialized, the health check will return `Unhealthy`. A standby node is `Healthy`.

If the client uses an authentication method with a login, for example AppRole, Kubernetes or UserPass, the client logs in before the first request. This login counts toward the timeout.
If the login fails, the health check will return `Unhealthy`, and the next check logs in again. Vault counts these attempts, so wrong credentials can lock the user if the user lockout is enabled.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Vault;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `IVaultClient` that is registered in the service collection.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `vault` and `secrets` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddVault("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Vault": {
      "<name>": {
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

builder.AddVault("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddVault("<name>", options => ..., "secrets");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
