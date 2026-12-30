# NetEvolve.HealthChecks.Sftp

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Sftp?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Sftp/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Sftp?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Sftp/)

This package contains a health check for servers that support SFTP, based on the [SSH.NET](https://www.nuget.org/packages/SSH.NET/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Sftp
```

## Health Check - SFTP Liveness
The health check is a liveness check. It verifies the host key of the server, authenticates, and optionally checks that a path exists. No file is read or written.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the server is unreachable, its host key does not match, the credentials are rejected or the path does not exist, the health check will return `Unhealthy`.
The private key file is read on every probe, but only decrypted again if its content or the passphrase has changed. The decrypted key stays in memory in the meantime.
A server that stops answering is reported as `Unhealthy` after 30 seconds, or after the configured timeout if it is longer.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Sftp;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The host key has to be known, otherwise the credentials could be sent to the wrong server. You get its fingerprint from the administrator of the server, or on the server itself with `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `sftp` and `ssh` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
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

### Variant 2: Builder based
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

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddSftp("<name>", options => ..., "ssh");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
