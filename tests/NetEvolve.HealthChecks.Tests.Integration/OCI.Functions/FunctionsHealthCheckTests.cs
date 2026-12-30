namespace NetEvolve.HealthChecks.Tests.Integration.OCI.Functions;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Functions;
using Oci.FunctionsService;

[TestGroup($"{nameof(OCI)}.{nameof(Functions)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class FunctionsHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public FunctionsHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCIFunctions_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIFunctions("TestContainerHealthy", options =>
                {
                    options.FunctionId = _container.FunctionId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<FunctionsManagementClient>(_ => _container.CreateClient(x => new FunctionsManagementClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIFunctions_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIFunctions("TestContainerDegraded", options =>
                {
                    options.FunctionId = _container.FunctionId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<FunctionsManagementClient>(_ => _container.CreateClient(x => new FunctionsManagementClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIFunctions_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIFunctions("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.FunctionId = _container.FunctionId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<FunctionsManagementClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new FunctionsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIFunctions_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIFunctions("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Functions:TestContainerHealthy:FunctionId", _container.FunctionId },
                        { "HealthChecks:OCI:Functions:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<FunctionsManagementClient>(_ =>
                    _container.CreateClient(x => new FunctionsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIFunctions_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIFunctions("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Functions:TestContainerDegraded:FunctionId", _container.FunctionId },
                        { "HealthChecks:OCI:Functions:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<FunctionsManagementClient>(_ =>
                    _container.CreateClient(x => new FunctionsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIFunctions_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIFunctions("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:Functions:TestContainerWithKeyedServiceHealthy:FunctionId",
                            _container.FunctionId
                        },
                        { "HealthChecks:OCI:Functions:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:OCI:Functions:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<FunctionsManagementClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new FunctionsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIFunctions_UseOptions_WhenFunctionDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIFunctions("TestContainerWhenFunctionDoesNotExistUnhealthy", options =>
                {
                    options.FunctionId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<FunctionsManagementClient>(_ =>
                    _container.CreateClient(x => new FunctionsManagementClient(x))
                ),
            cancellationToken: cancellationToken
        );
}
