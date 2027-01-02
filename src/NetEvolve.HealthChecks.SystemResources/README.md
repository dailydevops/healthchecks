# NetEvolve.HealthChecks.SystemResources

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.HealthChecks.SystemResources?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SystemResources/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.HealthChecks.SystemResources?logo=nuget)](https://www.nuget.org/packages/NetEvolve.HealthChecks.SystemResources/)
[![License](https://img.shields.io/github/license/dailydevops/healthchecks?logo=github)](https://github.com/dailydevops/healthchecks/blob/main/LICENSE)

This package contains health checks for the resources of the local system, based on the .NET base class library.
The health checks compare the free space of a drive and the memory of the process with configured thresholds.

## Features

- Check for the free space of a drive (`AddDiskSpace`)
- Check for the memory that the process uses (`AddProcessMemory`)
- Separate thresholds for `Degraded` and `Unhealthy`
- Configurable from code, `appsettings.json`, or any configuration provider
- Several instances can be registered under different names
- No dependency on a client library

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.HealthChecks.SystemResources
```

### .NET CLI

```bash
dotnet add package NetEvolve.HealthChecks.SystemResources
```

### PackageReference

```xml
<PackageReference Include="NetEvolve.HealthChecks.SystemResources" />
```

## Quick Start

```csharp
using NetEvolve.HealthChecks.SystemResources;

var builder = services.AddHealthChecks();

builder.AddDiskSpace("<name>", options =>
{
    options.Path = "<path>"; // required, e.g., "C:\\" or "/var/lib/data"
    options.DegradedBelowMegabytes = 2048; // optional, 0 disables the threshold
    options.UnhealthyBelowMegabytes = 512; // optional, 0 disables the threshold
});

builder.AddProcessMemory("<name>", options =>
{
    options.DegradedAboveMegabytes = 1024; // optional, 0 disables the threshold
    options.UnhealthyAboveMegabytes = 2048; // optional, 0 disables the threshold
});
```

Every health check needs at least one threshold. The values above are examples, not defaults.

## Usage

After adding the package, you need to import the namespace and add the health checks to the health check builder.

```csharp
using NetEvolve.HealthChecks.SystemResources;
```

Therefore, you can use two different approaches. In both approaches you have to provide a name for the health check.

### Disk Space

The health check reads the free space of the drive that contains `Path`. It reads the space that the user of the process can use, which can be less than the free space of the drive, for example because of a quota.

- If the free space is below `UnhealthyBelowMegabytes`, the health check will return `Unhealthy`.
- If the free space is below `DegradedBelowMegabytes`, the health check will return `Degraded`.
- If the free space cannot be read, for example because the drive does not exist, the health check will return `Unhealthy`.
- If reading needs longer than the configured timeout, the health check will return `Degraded`.

`Path` must be fully qualified. On Windows the drive of the path is checked, and network paths (UNC) are not supported. On Linux and macOS the file system that contains the path is checked.

### Process Memory

The health check reads the physical memory that is mapped to the process (working set).

- If the memory is above `UnhealthyAboveMegabytes`, the health check will return `Unhealthy`.
- If the memory is above `DegradedAboveMegabytes`, the health check will return `Degraded`.

The working set is not the managed heap, and it is not the memory limit of a container. Choose the thresholds with a margin below such a limit.

## Configuration

### Parameters

- `name`: The name of the health check. The name is used to identify the configuration object. It is required and must be unique within the application.
- `options`: The configuration options for the health check. If you don't provide any options, the health check will use the configuration based approach.
- `tags`: The tags for the health check. The tags `system` and `disk` (`AddDiskSpace`) or `system` and `memory` (`AddProcessMemory`) are always used as default and combined with the user input. You can provide additional tags to group or filter the health checks.

### Variant 1: Configuration based

The first one is to use the configuration based approach. This approach is recommended if you have multiple drives to check.

```csharp
var builder = services.AddHealthChecks();

builder.AddDiskSpace("<name>");
builder.AddProcessMemory("<name>");
```

The configuration looks like this:

```json
{
  ..., // other configuration
  "HealthChecks": {
    "DiskSpace": {
      "<name>": {
        "Path": "<path>", // required, e.g., "C:\\" or "/var/lib/data"
        "DegradedBelowMegabytes": 2048, // optional, 0 disables the threshold
        "UnhealthyBelowMegabytes": 512, // optional, 0 disables the threshold
        "Timeout": 1000 // optional, timeout in milliseconds, default is 1000 milliseconds
      }
    },
    "ProcessMemory": {
      "<name>": {
        "DegradedAboveMegabytes": 1024, // optional, 0 disables the threshold
        "UnhealthyAboveMegabytes": 2048, // optional, 0 disables the threshold
        "Timeout": 1000 // optional, timeout in milliseconds, default is 1000 milliseconds
      }
    }
  }
}
```

### Variant 2: Builder based

The second approach is to use the builder based approach. This approach is recommended if you only have one drive to check or dynamic programmatic values.

```csharp
var builder = services.AddHealthChecks();

builder.AddDiskSpace("<name>", options =>
{
    options.Path = "<path>"; // required, e.g., "C:\\" or "/var/lib/data"
    options.DegradedBelowMegabytes = 2048; // optional, 0 disables the threshold
    options.UnhealthyBelowMegabytes = 512; // optional, 0 disables the threshold
    options.Timeout = 1000; // optional, timeout in milliseconds, default is 1000 milliseconds
});

builder.AddProcessMemory("<name>", options =>
{
    options.DegradedAboveMegabytes = 1024; // optional, 0 disables the threshold
    options.UnhealthyAboveMegabytes = 2048; // optional, 0 disables the threshold
    options.Timeout = 1000; // optional, timeout in milliseconds, default is 1000 milliseconds
});
```

### Thresholds

One megabyte is 1,048,576 bytes. If both thresholds of a health check are set, the threshold for `Degraded` must be reached first: for the disk space it must be greater than the threshold for `Unhealthy`, for the process memory it must be less.

### Tags

You can provide additional tags to every health check, to group or filter them.

```csharp
var builder = services.AddHealthChecks();

builder.AddDiskSpace("<name>", options => ..., "infrastructure", "custom");
```

## Requirements

- .NET 10.0 or higher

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
