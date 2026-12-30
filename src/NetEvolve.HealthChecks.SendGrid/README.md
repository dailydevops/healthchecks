# NetEvolve.HealthChecks.SendGrid

[![NuGet](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.SendGrid?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SendGrid/)
[![NuGet](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SendGrid?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SendGrid/)

This package contains a health check for [SendGrid](https://sendgrid.com/), based on the [SendGrid](https://www.nuget.org/packages/SendGrid/) package.

:bulb: This package is available for .NET 8.0 and later.

## Installation
To use this package, you need to add the package to your project. You can do this by using the NuGet package manager or by using the dotnet CLI.
```powershell
dotnet add package NetEvolve.HealthChecks.SendGrid
```

## Health Check - SendGrid Liveness
The health check is a liveness check. It requests the permissions of the API key and checks that the key is allowed to send mails. No mail is sent.
If the operation needs longer than the configured timeout, the health check will return `Degraded`.
If SendGrid is unreachable, rejects the API key, or the API key does not have the permission `mail.send`, the health check will return `Unhealthy`.

## Usage
After adding the package, you need to import the namespace and add the health check to the health check builder.
```csharp
using NetEvolve.HealthChecks.SendGrid;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

The health check uses the `ISendGridClient` that is registered in the service collection, for example with `AddSendGrid` of the package [SendGrid.Extensions.DependencyInjection](https://www.nuget.org/packages/SendGrid.Extensions.DependencyInjection/).

### Parameters
- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `sendgrid` and `mail` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based
The first one is to use the configuration based approach. This approach is recommended if you have multiple instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddSendGrid("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "SendGrid": {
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

builder.AddSendGrid("<name>", options =>
{
    options.KeyedService = "<key>"; // optional, used when multiple clients are registered
    options.Timeout = 100; // optional, timeout in milliseconds, default is 100 milliseconds
});
```

### :bulb: You can always provide tags to all health checks, for grouping or filtering.

```csharp
var builder = services.AddHealthChecks();

builder.AddSendGrid("<name>", options => ..., "mail");
```

## License

This project is licensed under the MIT License - see the [LICENSE](https://raw.githubusercontent.com/dailydevops/healthchecks/refs/heads/main/LICENSE) file for details.
