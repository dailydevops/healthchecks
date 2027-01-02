# NetEvolve.HealthChecks.SslCertificate

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.SslCertificate?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SslCertificate/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SslCertificate?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SslCertificate/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for the TLS certificate of a remote endpoint, based on the .NET base class library.
The health check verifies that the certificate is valid, and warns before it expires.

## Features

- Liveness check without an additional client library
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.SslCertificate
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.SslCertificate
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.SslCertificate" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.SslCertificate;

var builder = services.AddHealthChecks();

builder.AddSslCertificate("<name>", options =>
{
    options.Host = "<host-name>"; // required
    options.Port = 443; // optional, default is 443
    options.ExpiryThreshold = TimeSpan.FromDays(30); // optional, default is 30 days
    options.CheckCertificateRevocation = true; // optional, default is true
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

## Usage

### TLS Certificate

The health check opens a TLS connection to the configured host and port and reads the certificate of the endpoint. It sends no request over the connection.

- If the certificate is expired, or if the platform rejects it, the health check will return `Unhealthy`. The platform rejects a certificate whose chain is not trusted or whose name does not match `Host`.
- If the endpoint is not reachable, the health check will return `Unhealthy`.
- If the certificate is revoked, or if its revocation status cannot be checked, the health check will return `Unhealthy`.
- If the certificate expires within `ExpiryThreshold`, the health check will return `Degraded`. `TimeSpan.Zero` disables this warning.
- If the connection needs longer than the configured timeout, the health check will return `Degraded`.

The health check uses the validation of the platform. It does not change the validation of any other connection of the application.

The current time comes from the `TimeProvider` of the service collection, if one is registered.

After adding the package, you need to import the namespace and add the health check to the health check builder.

```csharp
using NetEvolve.HealthChecks.SslCertificate;
```

Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Certificate revocation

By default the health check asks the certificate authority whether the certificate is revoked (`CheckCertificateRevocation`). For this, the application needs network access to the revocation service (OCSP or CRL) that the certificate names. Without this access the health check returns `Unhealthy` with the text `The revocation status of the certificate cannot be checked.`

Set `CheckCertificateRevocation` to `false` if the application cannot reach the revocation service. The health check then does not notice a revoked certificate.

### Private certificate authority

A certificate of a private certificate authority is valid if the root certificate is in the trust store of the system. If that is not possible, set `ChainPolicy` by code:

```csharp
builder.AddSslCertificate("<name>", options =>
{
    options.Host = "<host-name>";
    options.ChainPolicy = new X509ChainPolicy
    {
        TrustMode = X509ChainTrustMode.CustomRootTrust,
        CustomTrustStore = { rootCertificate },
    };
});
```

> [!WARNING]
> `ChainPolicy` replaces the chain validation of the platform. A policy with verification flags such as `AllowUnknownCertificateAuthority` accepts certificates that nobody has verified. Only extend the trust, do not switch checks off.

- `ChainPolicy` can be set by code only. Values from the configuration are ignored.
- If `ChainPolicy` is set, its `RevocationMode` replaces `CheckCertificateRevocation`. The default of a new `X509ChainPolicy` is `Online`.
- The name of the certificate is always compared with `Host`. A policy does not change that.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `ssl`, `tls` and `certificate` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple endpoints to check.

```csharp
var builder = services.AddHealthChecks();

builder.AddSslCertificate("<name>");
```

The configuration looks like this:

```json
{
  ..., // other configuration
  "HealthChecks": {
    "SslCertificate": {
      "<name>": {
        "Host": "<host-name>", // required
        "Port": 443, // optional, default is 443
        "ExpiryThreshold": "30.00:00:00", // optional, default is 30 days
        "CheckCertificateRevocation": true, // optional, default is true
        "Timeout": 5000 // optional, timeout in milliseconds, default is 5000 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one endpoint to check or dynamic programmatic values.

```csharp
var builder = services.AddHealthChecks();

builder.AddSslCertificate("<name>", options =>
{
    options.Host = "<host-name>"; // required
    options.Port = 443; // optional, default is 443
    options.ExpiryThreshold = TimeSpan.FromDays(30); // optional, default is 30 days
    options.CheckCertificateRevocation = true; // optional, default is true
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSslCertificate("<name>", options => ..., "network", "custom");
```

## Requirements

- .NET 10.0 or higher
- Network access from your application to the checked endpoint

## Related Packages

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
