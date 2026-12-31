# NetEvolve.HealthChecks.Sftp

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Sftp?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Sftp/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Sftp?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Sftp/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for servers that support SFTP, based on the [SSH.NET](https://www.nuget.org/packages/SSH.NET/) package.

## Features

- Liveness check based on [`SSH.NET`](https://www.nuget.org/packages/SSH.NET/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `sftp`, `ssh` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Sftp
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Sftp
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Sftp" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Sftp;

var builder = services.AddHealthChecks();

builder.AddSftp("<name>", options =>
{
    options.Host = "<host>"; // required
    options.Port = 22; // optional, default is 22
    options.HostKeyFingerprint = "SHA256:<fingerprint>"; // required unless AllowUntrustedHostKey is set
    options.AllowUntrustedHostKey = false; // optional, default is false. Do not use this in production
    options.Username = "<username>"; // required
    options.Password = "<password>"; // optional, either the password or the private key is required
    options.PrivateKeyPath = "<private-key-path>"; // optional, takes precedence over the password
    options.PrivateKeyPassphrase = "<private-key-passphrase>"; // optional
    options.Path = "/upload"; // optional, a path that must exist on the server
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

## Usage

### SFTP Liveness

The health check is a liveness check. It verifies the host key of the server, authenticates, and optionally checks that a path exists. No file is read or written.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the server is unreachable, its host key does not match, the credentials are rejected or the path does not exist, the health check will return `Unhealthy`.
The private key file is read on every probe, but only decrypted again if its content or the passphrase has changed. The decrypted key stays in memory in the meantime.
A server that stops answering is reported as `Unhealthy` after 30 seconds, or after the configured timeout if it is longer.

### Usage

After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Sftp;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The host key has to be known, otherwise the credentials could be sent to the wrong server. You get its fingerprint from the administrator of the server, or on the server itself with `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`.

## Configuration

### Usage

#### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `sftp` and `ssh` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

#### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSftp("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Sftp": {
      "<name>": {
        "Host": "<host>", // required
        "Port": 22, // optional, default is 22
        "HostKeyFingerprint": "SHA256:<fingerprint>", // required unless AllowUntrustedHostKey is set
        "AllowUntrustedHostKey": false, // optional, default is false. Do not use this in production
        "Username": "<username>", // required
        "Password": "<password>", // optional, either the password or the private key is required
        "PrivateKeyPath": "<private-key-path>", // optional, takes precedence over the password
        "PrivateKeyPassphrase": "<private-key-passphrase>", // optional
        "Path": "/upload", // optional, a path that must exist on the server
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

builder.AddSftp("<name>", options =>
{
    options.Host = "<host>"; // required
    options.Port = 22; // optional, default is 22
    options.HostKeyFingerprint = "SHA256:<fingerprint>"; // required unless AllowUntrustedHostKey is set
    options.AllowUntrustedHostKey = false; // optional, default is false. Do not use this in production
    options.Username = "<username>"; // required
    options.Password = "<password>"; // optional, either the password or the private key is required
    options.PrivateKeyPath = "<private-key-path>"; // optional, takes precedence over the password
    options.PrivateKeyPassphrase = "<private-key-passphrase>"; // optional
    options.Path = "/upload"; // optional, a path that must exist on the server
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

#### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddSftp("<name>", options => ..., "ssh");
```

## Requirements

- .NET 10.0 or higher
- `SSH.NET`, installed as a dependency of this package
- Network or file access from your application to the checked service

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
