# NetEvolve.HealthChecks.Azure.KeyVault

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Azure.KeyVault?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.KeyVault/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Azure.KeyVault?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Azure.KeyVault/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides health checks for Azure Key Vault, based on the packages [Azure.Security.KeyVault.Secrets](https://www.nuget.org/packages/Azure.Security.KeyVault.Secrets/), [Azure.Security.KeyVault.Keys](https://www.nuget.org/packages/Azure.Security.KeyVault.Keys/) and [Azure.Security.KeyVault.Certificates](https://www.nuget.org/packages/Azure.Security.KeyVault.Certificates/). The main purpose is to check that the secrets, the keys, or the certificates of an Azure Key Vault are reachable and that the client can connect to it.

## Features

- Liveness checks for secrets, keys and certificates, based on [`Azure.Identity`](https://www.nuget.org/packages/Azure.Identity/), [`Azure.Security.KeyVault.Secrets`](https://www.nuget.org/packages/Azure.Security.KeyVault.Secrets/), [`Azure.Security.KeyVault.Keys`](https://www.nuget.org/packages/Azure.Security.KeyVault.Keys/), [`Azure.Security.KeyVault.Certificates`](https://www.nuget.org/packages/Azure.Security.KeyVault.Certificates/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `security`, `azure`, `keyvault` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Azure.KeyVault
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Azure.KeyVault
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Azure.KeyVault" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Azure.KeyVault;

var builder = services.AddHealthChecks();

builder.AddKeyVaultSecretAvailability("<name>", options =>
{
    options.VaultUri = new Uri("https://your-keyvault.vault.azure.net/");
    options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
    ...
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### Available health checks

The package contains one health check for each part of a Key Vault. All three are configured in the same way. The sections below use the check for secrets as the example.

| Check for | Method | Configuration section | Options | Client |
| --- | --- | --- | --- | --- |
| Secrets | `AddKeyVaultSecretAvailability` | `HealthChecks:AzureKeyVaultSecret` | `KeyVaultSecretAvailableOptions` | `SecretClient` |
| Keys | `AddKeyVaultKeyAvailability` | `HealthChecks:AzureKeyVaultKey` | `KeyVaultKeyAvailableOptions` | `KeyClient` |
| Certificates | `AddKeyVaultCertificateAvailability` | `HealthChecks:AzureKeyVaultCertificate` | `KeyVaultCertificateAvailableOptions` | `CertificateClient` |

Each check requests the first page of the properties. It never reads the value of a secret, key material, or the content of a certificate. The identity needs the permission to list the secrets, the keys, or the certificates.

### Azure Key Vault Secret Availability

The health check is a liveness check. It will check that the Azure Key Vault secret store is reachable and that the client can connect to it. If the service needs longer than the configured timeout to respond, the health check will return `Degraded`. If the service is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Azure.KeyVault` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Azure.KeyVault;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Azure Key Vault Secret Availability

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `security`, `azure` and `keyvault` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:AzureKeyVaultSecret` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddKeyVaultSecretAvailability("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "AzureKeyVaultSecret": {
      "<name>": {
        "VaultUri": "https://your-keyvault.vault.azure.net/", // required for non-ServiceProvider modes
        "Mode": "DefaultAzureCredentials", // required, one of the client creation modes below
        "TenantId": "<tenant-id>", // optional, required when Mode is ClientSecretCredential
        "ClientId": "<client-id>", // optional, required when Mode is ClientSecretCredential
        "ClientSecret": "<client-secret>", // optional, required when Mode is ClientSecretCredential
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

#### Variant 2: Options based

The second one is to use the options based approach. Therefore, you have to create an instance of `KeyVaultSecretAvailableOptions` and provide the configuration.
```csharp
var builder = services.AddHealthChecks();

builder.AddKeyVaultSecretAvailability("<name>", options =>
{
    options.VaultUri = new Uri("https://your-keyvault.vault.azure.net/");
    options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
    ...
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Configuration

#### Client Creation Modes

The package supports three different modes to create the client (`SecretClient`, `KeyClient` or `CertificateClient`):

- **ServiceProvider**: Retrieves the client from the service provider. This requires registering `SecretClient` in the dependency injection container.
- **DefaultAzureCredentials**: Creates a client using Azure Default Credentials. This is recommended for production environments and supports managed identities.
- **ClientSecretCredential**: Creates a client using a client secret. This is useful for service-to-service authentication scenarios.

#### Mode: ServiceProvider

When using the `ServiceProvider` mode, you need to register the `SecretClient` in the service collection:

```csharp
// Register SecretClient
services.AddSingleton(sp =>
    new SecretClient(
        new Uri("https://your-keyvault.vault.azure.net/"),
        new DefaultAzureCredential()));

// Add health check
services
    .AddHealthChecks()
    .AddKeyVaultSecretAvailability(
        "KeyVaultSecret",
        options =>
        {
            options.Mode = KeyVaultClientCreationMode.ServiceProvider;
        });
```

You can also use keyed services for multiple Key Vault clients:

```csharp
// Register keyed SecretClient
services.AddKeyedSingleton("MyKeyVaultClient", (sp, key) =>
    new SecretClient(
        new Uri("https://your-keyvault.vault.azure.net/"),
        new DefaultAzureCredential()));

// Add health check with keyed service
services
    .AddHealthChecks()
    .AddKeyVaultSecretAvailability(
        "KeyVaultSecret",
        options =>
        {
            options.Mode = KeyVaultClientCreationMode.ServiceProvider;
            options.KeyedService = "MyKeyVaultClient";
        });
```

#### Mode: DefaultAzureCredentials

When using the `DefaultAzureCredentials` mode, the health check will create a `SecretClient` using the `DefaultAzureCredential`:

```csharp
services
    .AddHealthChecks()
    .AddKeyVaultSecretAvailability(
        "KeyVaultSecret",
        options =>
        {
            options.VaultUri = new Uri("https://your-keyvault.vault.azure.net/");
            options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
        });
```

#### Mode: ClientSecretCredential

When using the `ClientSecretCredential` mode, the health check will create a `SecretClient` using the provided client credentials:

```csharp
services
    .AddHealthChecks()
    .AddKeyVaultSecretAvailability(
        "KeyVaultSecret",
        options =>
        {
            options.VaultUri = new Uri("https://your-keyvault.vault.azure.net/");
            options.TenantId = "your-tenant-id";
            options.ClientId = "your-client-id";
            options.ClientSecret = "your-client-secret";
            options.Mode = KeyVaultClientCreationMode.ClientSecretCredential;
        });
```

#### Advanced Configuration

You can configure the `SecretClientOptions` by providing a configuration action:

```csharp
services
    .AddHealthChecks()
    .AddKeyVaultSecretAvailability(
        "KeyVaultSecret",
        options =>
        {
            options.VaultUri = new Uri("https://your-keyvault.vault.azure.net/");
            options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
            options.ConfigureClientOptions = clientOptions =>
            {
                clientOptions.Retry.MaxRetries = 3;
                clientOptions.Retry.Delay = TimeSpan.FromSeconds(1);
            };
        });
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddKeyVaultSecretAvailability("<name>", options => ..., "vault");
```

## Requirements

- .NET 10.0 or higher
- `Azure.Identity`, `Azure.Security.KeyVault.Secrets`, `Azure.Security.KeyVault.Keys`, `Azure.Security.KeyVault.Certificates`, installed as dependencies of this package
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
