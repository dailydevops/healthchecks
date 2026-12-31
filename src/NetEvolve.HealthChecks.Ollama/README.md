# NetEvolve.HealthChecks.Ollama

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Ollama?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Ollama/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Ollama?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Ollama/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for Ollama, based on the [OllamaSharp](https://www.nuget.org/packages/OllamaSharp/) package.
The main purpose is to check that the Ollama instance is reachable and that the client can connect to it.

## Features

- Liveness check based on [`OllamaSharp`](https://www.nuget.org/packages/OllamaSharp/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `ollama`, `ai` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Ollama
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Ollama
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Ollama" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Ollama;

var builder = services.AddHealthChecks();

builder.AddOllama("<name>", options =>
{
    options.ClientMode = ClientMode.ServiceUrl; // optional, default is `ClientMode.ServiceProvider`
    options.Uri = new Uri("<ollama uri>"); // required for `ClientMode.ServiceUrl`, e.g., "http://localhost:11434"
    options.KeyedService = "<key>"; // optional, only used for `ClientMode.ServiceProvider`
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

## Usage

### Ollama Liveness

The health check is a liveness check. It will check that the Ollama instance is reachable and that the client can connect to it.
If the instance needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the instance is not reachable, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Ollama` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Ollama;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `ollama` and `ai` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Ollama` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddOllama("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Ollama": {
      "<name>": {
        "ClientMode": "ServiceUrl", // optional, `ServiceUrl` or `ServiceProvider`, default is `ServiceProvider`
        "Uri": "<ollama uri>", // required for `ServiceUrl`, e.g., "http://localhost:11434"
        "KeyedService": "<key>", // optional, only used for `ServiceProvider`, when multiple clients are registered
        "Timeout": 5000 // optional, timeout in milliseconds, default is 5000 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one Ollama instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddOllama("<name>", options =>
{
    options.ClientMode = ClientMode.ServiceUrl; // optional, default is `ClientMode.ServiceProvider`
    options.Uri = new Uri("<ollama uri>"); // required for `ClientMode.ServiceUrl`, e.g., "http://localhost:11434"
    options.KeyedService = "<key>"; // optional, only used for `ClientMode.ServiceProvider`
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

### Client modes

- `ServiceProvider`: The health check uses the `OllamaApiClient` that is registered in the service collection, and ignores `Uri`. If no client is registered, the health check will return `Unhealthy`. This is the default.
- `ServiceUrl`: The health check creates its own client for the configured `Uri`.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddOllama("<name>", options => ..., "ollama");
```

## Requirements

- .NET 10.0 or higher
- `OllamaSharp`, installed as a dependency of this package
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
