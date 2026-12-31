# NetEvolve.HealthChecks.QuestDB

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.QuestDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.QuestDB/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.QuestDB?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.QuestDB/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for QuestDB databases. The implementation uses `HttpClient` to send a GET request to the QuestDB status endpoint and evaluates the HTTP response status code.
The main purpose is to check if the QuestDB database is available by monitoring the checked endpoint (`status/health`). The health check returns healthy or unhealthy based on the HTTP response.

## Features

- Liveness check without an additional client library
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Default tags `questdb`, `database` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.QuestDB
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.QuestDB
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.QuestDB" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.QuestDB;

var builder = services.AddHealthChecks();

builder.AddQuestDB("<name>", options =>
{
    options.StatusUri = "<http-api-uri>"; // uri to the db api to run the status request against
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

## Usage

### QuestDB Liveness

The health check is a liveness check. It checks if the QuestDB database is available and if the database is online.
If the query needs longer than the configured timeout, the health check will return `Degraded`.
If the query fails, for whatever reason, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.QuestDB` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.QuestDB;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration-based approach.
- `tags`: The tags for the health check. The tags `questdb` and `database` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration-based

The first one is to use the configuration-based approach. This approach is recommended if you have multiple QuestDB instances to check.
```csharp
var builder = services.AddHealthChecks();

builder.AddQuestDB("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "QuestDB": {
      "<name>": {
        "StatusUri": "<http-api-uri>", // uri to the db api to run the status request against
        "Timeout": "<timeout>" // optional, default is 100 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder-based

The second approach is to use the builder-based approach. This approach is recommended if you only have one QuestDB instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddQuestDB("<name>", options =>
{
    options.StatusUri = "<http-api-uri>"; // uri to the db api to run the status request against
    options.Timeout = 100; // optional, default is 100 milliseconds
});
```

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddQuestDB("<name>", options => ..., "questdb", "database");
```

## Requirements

- .NET 10.0 or higher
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
