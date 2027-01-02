# NetEvolve.HealthChecks.Grpc

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Grpc?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Grpc/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Grpc?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Grpc/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for services that implement the [gRPC health checking protocol](https://github.com/grpc/grpc/blob/master/doc/health-checking.md), based on the [Grpc.HealthCheck](https://www.nuget.org/packages/Grpc.HealthCheck/) package.
The health check asks the health service of a gRPC server for the status of the server or of one of its services.

## Features

- Check based on [`Grpc.HealthCheck`](https://www.nuget.org/packages/Grpc.HealthCheck/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own channel
- Default tag `grpc` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Grpc
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Grpc
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Grpc" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Grpc;

var builder = services.AddHealthChecks();

builder.AddGrpc("<name>", options =>
{
    options.ClientMode = ClientMode.Address; // optional, default is `ClientMode.ServiceProvider`
    options.Address = new Uri("<address>"); // required for `ClientMode.Address`, e.g., "https://localhost:5001"
    options.ServiceName = "<service name>"; // optional, default is an empty string
    options.KeyedService = "<key>"; // optional, only used for `ClientMode.ServiceProvider`
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

## Usage

### gRPC Health Checking Protocol

The health check calls `Check` of the service `grpc.health.v1.Health` with the configured `ServiceName`. By convention of the protocol, an empty service name asks for the status of the whole server.

- If the answer is `SERVING`, the health check will return `Healthy`.
- If the answer is any other status, for example `NOT_SERVING`, the health check will return `Unhealthy`.
- If the server does not know the service name, or does not implement the protocol, the health check will return `Unhealthy`.
- If the server is not reachable, the health check will return `Unhealthy`.
- If the server needs longer than the configured timeout to respond, the health check will return `Degraded`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Grpc` and add the health check to the service collection.

```csharp
using NetEvolve.HealthChecks.Grpc;
```

Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tag `grpc` is always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Grpc` to your `appsettings.json` file.

```csharp
var builder = services.AddHealthChecks();

builder.AddGrpc("<name>");
```

The configuration looks like this:

```json
{
  ..., // other configuration
  "HealthChecks": {
    "Grpc": {
      "<name>": {
        "ClientMode": "Address", // optional, `Address` or `ServiceProvider`, default is `ServiceProvider`
        "Address": "<address>", // required for `Address`, e.g., "https://localhost:5001"
        "ServiceName": "<service name>", // optional, default is an empty string
        "KeyedService": "<key>", // optional, only used for `ServiceProvider`, when multiple clients are registered
        "Timeout": 5000 // optional, timeout in milliseconds, default is 5000 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one gRPC server to check or dynamic programmatic values.

```csharp
var builder = services.AddHealthChecks();

builder.AddGrpc("<name>", options =>
{
    options.ClientMode = ClientMode.Address; // optional, default is `ClientMode.ServiceProvider`
    options.Address = new Uri("<address>"); // required for `ClientMode.Address`, e.g., "https://localhost:5001"
    options.ServiceName = "<service name>"; // optional, default is an empty string
    options.KeyedService = "<key>"; // optional, only used for `ClientMode.ServiceProvider`
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

### Client modes

- `ServiceProvider`: The health check uses the `Health.HealthClient` that is registered in the service collection, and ignores `Address`. If no client is registered, the health check will return `Unhealthy`. This is the default. Use this mode if the server needs credentials, interceptors or a special channel configuration.
- `Address`: The health check creates its own channel for the configured `Address`. The scheme must be `http` or `https`. The channel sends no credentials.

With the scheme `http` the connection is not encrypted. Use `https` for every server outside of a trusted network. The certificate of the server is validated by the platform.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddGrpc("<name>", options => ..., "rpc");
```

## Requirements

- .NET 10.0 or higher
- `Grpc.HealthCheck`, installed as a dependency of this package
- Network access from your application to the checked server
- A server that registers the gRPC health service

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
