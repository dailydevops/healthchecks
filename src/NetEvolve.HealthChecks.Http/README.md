# NetEvolve.HealthChecks.Http

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Http?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Http/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Http?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Http/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains a health check for HTTP endpoints, based on the `HttpClient`.
The health check verifies that HTTP endpoints respond with expected status codes within a configured timeout.

## Features

- Liveness check without an additional client library
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Http
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Http
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Http" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Http;

var builder = services.AddHealthChecks();

builder.AddHttp("<name>", options =>
{
    options.Uri = "<endpoint-uri>"; // optional if the HttpClient has a base address, otherwise required
    options.HttpMethod = "<http-method>"; // optional, default is "GET"
    options.ExpectedHttpStatusCodes.Clear(); // optional, removes the default 200
    options.ExpectedHttpStatusCodes.Add(204); // optional, default is [200]
    options.Headers["Authorization"] = "Bearer <token>"; // optional
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 3000; // optional, default is 5000 milliseconds
    options.Content = "<request-body>"; // optional, default is null
    options.ContentType = "application/json"; // optional, default is "application/json"
    options.AllowAutoRedirect = true; // optional, default is true
});
```

## Usage

### HTTP Endpoint Liveness

The health check is a liveness check that verifies an HTTP endpoint is reachable and responds with expected status codes.
If the endpoint takes longer than the configured timeout to respond, the health check will return `Degraded`.
If the endpoint is not reachable or returns an unexpected status code, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Http` and add the health check to the service collection.

```csharp
using NetEvolve.HealthChecks.Http;
```

You can use two different approaches to add the health check. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `http` and `endpoint` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Http` to your `appsettings.json` file.

```csharp
var builder = services.AddHealthChecks();

builder.AddHttp("<name>");
```

The configuration looks like this:

```json
{
    ..., // other configuration
    "HealthChecks": {
        "Http": {
            "<name>": {
                "Uri": "<endpoint-uri>", // optional if the HttpClient has a base address, otherwise required
                "HttpMethod": "<http-method>", // optional, default is "GET"
                "ExpectedHttpStatusCodes": [200, 201], // optional, replaces the default [200]
                "Headers": { // optional, default is empty
                    "Authorization": "Bearer <token>",
                    "User-Agent": "HealthCheck/1.0"
                },
                "KeyedService": "<key>", // optional, must be given if you want to access a keyed service
                "Timeout": "<timeout-in-ms>", // optional, default is 5000 milliseconds
                "Content": "<request-body>", // optional, default is null
                "ContentType": "<content-type>", // optional, default is "application/json"
                "AllowAutoRedirect": true // optional, default is true
            }
        }
    }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one HTTP endpoint to check or dynamic programmatic values.

```csharp
var builder = services.AddHealthChecks();

builder.AddHttp("<name>", options =>
{
    options.Uri = "<endpoint-uri>"; // optional if the HttpClient has a base address, otherwise required
    options.HttpMethod = "<http-method>"; // optional, default is "GET"
    options.ExpectedHttpStatusCodes.Clear(); // optional, removes the default 200
    options.ExpectedHttpStatusCodes.Add(204); // optional, default is [200]
    options.Headers["Authorization"] = "Bearer <token>"; // optional
    options.KeyedService = "<key>"; // optional, must be given if you want to access a keyed service
    options.Timeout = 3000; // optional, default is 5000 milliseconds
    options.Content = "<request-body>"; // optional, default is null
    options.ContentType = "application/json"; // optional, default is "application/json"
    options.AllowAutoRedirect = true; // optional, default is true
});
```

### Redirects

By default, the `HttpClient` of the application is used, which normally follows redirects.
If `AllowAutoRedirect` is `false`, redirects are not followed and the status code of the first response is evaluated. A redirect is then `Unhealthy`, unless its status code is expected.
- The health check uses its own `HttpClient` in this case. Settings of the application's `HttpClient`, such as `BaseAddress` or default headers, do not apply, so `Uri` must be absolute.
- The option is ignored if `KeyedService` is set. The keyed `HttpClient` decides whether redirects are followed.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddHttp("<name>", options => ..., "http", "api");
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
