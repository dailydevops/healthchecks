# NetEvolve.HealthChecks.Smtp

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Smtp?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Smtp/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Smtp?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Smtp/)

This package contains a health check for mail servers that support SMTP, based on the [MailKit](https://www.nuget.org/packages/MailKit/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.Smtp
```

## Health Check - SMTP Liveness
The health check is a liveness check. It connects to the mail server, authenticates if a user name is configured, and sends `NOOP`. The check never sends a mail.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If the server is unreachable, its certificate is not trusted or the credentials are rejected, the health check will return `Unhealthy`, even if the failure arrives after the configured timeout.
A server that stops answering is reported as `Unhealthy` after 30 seconds, or after the configured timeout if it is longer. Unlike in other health checks, this limit also applies if `Timeout` is `-1`.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.Smtp;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `smtp` and `mail` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSmtp("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Smtp": {
      "<name>": {
        "Host": "<host>", // required
        "Port": 587, // optional, default is 587
        "SecureSocketOptions": "StartTls", // optional, default is StartTls. Use SslOnConnect for port 465
        "Username": "<username>", // optional, the check only authenticates if it is set
        "Password": "<password>", // optional, required if a user name is set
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

builder.AddSmtp("<name>", options =>
{
    options.Host = "<host>"; // required
    options.Port = 587; // optional, default is 587
    options.SecureSocketOptions = SecureSocketOptions.StartTls; // optional, default is StartTls. Use SslOnConnect for port 465
    options.Username = "<username>"; // optional, the check only authenticates if it is set
    options.Password = "<password>"; // optional, required if a user name is set
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddSmtp("<name>", options => ..., "mail");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
