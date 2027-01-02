# NetEvolve.HealthChecks.Stripe

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.Stripe?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Stripe/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.Stripe?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.Stripe/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package provides a health check for the Stripe API, based on the [Stripe](https://www.nuget.org/packages/Stripe.net/) package.
The main purpose is to check that the service is reachable and that it accepts the credentials of the client.

## Features

- Liveness check based on [`Stripe.net`](https://www.nuget.org/packages/Stripe.net/)
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- Reports `Degraded` when a successful answer takes longer than the configured timeout
- Uses a client from the service collection or creates its own one
- Default tags `stripe`, `payment` for grouping and filtering

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.Stripe
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.Stripe
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.Stripe" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.Stripe;

var builder = services.AddHealthChecks();

builder.AddStripe("<name>", options =>
{
    options.ClientMode = ClientMode.ApiKey; // optional, default is `ClientMode.ServiceProvider`
    options.ApiKey = "<api-key>"; // required for `ClientMode.ApiKey`
    options.Endpoint = new Uri("<endpoint>"); // optional, for a mock of the API such as `stripe-mock`
    options.KeyedService = "<key>"; // optional, only used for `ClientMode.ServiceProvider`
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

## Usage

### Stripe Liveness

The health check is a liveness check. It requests the balance of the account. This request only reads, the health check never creates or changes an object.
If the service needs longer than the configured timeout to respond, the health check will return `Degraded`.
If the service is not reachable or rejects the credentials, the health check will return `Unhealthy`.

After adding the package, you need to import the namespace `NetEvolve.HealthChecks.Stripe` and add the health check to the service collection.
```csharp
using NetEvolve.HealthChecks.Stripe;
```
Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `stripe` and `payment` are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. Therefore, you have to add the configuration section `HealthChecks:Stripe` to your `appsettings.json` file.
```csharp
var builder = services.AddHealthChecks();

builder.AddStripe("<name>");
```

The configuration looks like this:
```json
{
  ..., // other configuration
  "HealthChecks": {
    "Stripe": {
      "<name>": {
        "ClientMode": "ApiKey", // optional, `ApiKey` or `ServiceProvider`, default is `ServiceProvider`
        "ApiKey": "<api-key>", // required for `ApiKey`
        "Endpoint": "<endpoint>", // optional, for a mock of the API such as `stripe-mock`
        "KeyedService": "<key>", // optional, only used for `ServiceProvider`, when multiple clients are registered
        "Timeout": 5000 // optional, timeout in milliseconds, default is 5000 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one Stripe instance to check or dynamic programmatic values.
```csharp
var builder = services.AddHealthChecks();

builder.AddStripe("<name>", options =>
{
    options.ClientMode = ClientMode.ApiKey; // optional, default is `ClientMode.ServiceProvider`
    options.ApiKey = "<api-key>"; // required for `ClientMode.ApiKey`
    options.Endpoint = new Uri("<endpoint>"); // optional, for a mock of the API such as `stripe-mock`
    options.KeyedService = "<key>"; // optional, only used for `ClientMode.ServiceProvider`
    options.Timeout = 5000; // optional, timeout in milliseconds, default is 5000 milliseconds
});
```

### Client modes

- `ServiceProvider`: The health check uses the `IStripeClient` that is registered in the service collection, and ignores `ApiKey` and `Endpoint`. If no client is registered, the health check will return `Unhealthy`. This is the default.
- `ApiKey`: The health check creates its own client with the configured `ApiKey`. Without `Endpoint` the client uses the endpoint of Stripe. Set `Endpoint` only for a mock of the API, because the API key is sent to it. This client sends one request per check and does not repeat a failed request.

Load the API key from a secret store, for example with user secrets, environment variables or Azure Key Vault. Do not keep it in a configuration file that is part of the source code. Use a restricted key that has read access to the balance only.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddStripe("<name>", options => ..., "stripe");
```

## Requirements

- .NET 10.0 or higher
- `Stripe.net`, installed as a dependency of this package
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
