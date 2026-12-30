namespace NetEvolve.HealthChecks.Tests.Integration.OCI.NoSQL;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.NoSQL;
using Oci.NosqlService;

[TestGroup($"{nameof(OCI)}.{nameof(NoSQL)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class NoSQLHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public NoSQLHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCINoSQL_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCINoSQL("TestContainerHealthy", options =>
                {
                    options.TableNameOrId = FlociOciInstance.TableName;
                    options.CompartmentId = _container.CompartmentId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<NosqlClient>(_ => _container.CreateClient(x => new NosqlClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCINoSQL_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCINoSQL("TestContainerDegraded", options =>
                {
                    options.TableNameOrId = FlociOciInstance.TableName;
                    options.CompartmentId = _container.CompartmentId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<NosqlClient>(_ => _container.CreateClient(x => new NosqlClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCINoSQL_UseOptions_WithKeyedService_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCINoSQL("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.TableNameOrId = FlociOciInstance.TableName;
                    options.CompartmentId = _container.CompartmentId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<NosqlClient>("test-key", (_, _) => _container.CreateClient(x => new NosqlClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCINoSQL_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINoSQL("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:NoSQL:TestContainerHealthy:TableNameOrId", FlociOciInstance.TableName },
                        { "HealthChecks:OCI:NoSQL:TestContainerHealthy:CompartmentId", _container.CompartmentId },
                        { "HealthChecks:OCI:NoSQL:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<NosqlClient>(_ => _container.CreateClient(x => new NosqlClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINoSQL_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINoSQL("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:NoSQL:TestContainerDegraded:TableNameOrId", FlociOciInstance.TableName },
                        { "HealthChecks:OCI:NoSQL:TestContainerDegraded:CompartmentId", _container.CompartmentId },
                        { "HealthChecks:OCI:NoSQL:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<NosqlClient>(_ => _container.CreateClient(x => new NosqlClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINoSQL_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINoSQL("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:NoSQL:TestContainerWithKeyedServiceHealthy:TableNameOrId",
                            FlociOciInstance.TableName
                        },
                        {
                            "HealthChecks:OCI:NoSQL:TestContainerWithKeyedServiceHealthy:CompartmentId",
                            _container.CompartmentId
                        },
                        { "HealthChecks:OCI:NoSQL:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:OCI:NoSQL:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<NosqlClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new NosqlClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCINoSQL_UseOptions_WhenTableDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCINoSQL("TestContainerWhenTableDoesNotExistUnhealthy", options =>
                {
                    options.TableNameOrId = "invalid";
                    options.CompartmentId = _container.CompartmentId;
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<NosqlClient>(_ => _container.CreateClient(x => new NosqlClient(x))),
            cancellationToken: cancellationToken
        );
}
