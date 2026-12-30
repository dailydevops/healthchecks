namespace NetEvolve.HealthChecks.Tests.Integration.OCI.Streaming;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OCI.Streaming;
using Oci.StreamingService;

[TestGroup($"{nameof(OCI)}.{nameof(Streaming)}")]
[TestGroup("Z05TestGroup")]
[ClassDataSource<FlociOciInstance>(Shared = SharedType.PerTestSession)]
public sealed class StreamingHealthCheckTests : HealthCheckTestBase
{
    private readonly FlociOciInstance _container;

    public StreamingHealthCheckTests(FlociOciInstance container) => _container = container;

    [Test]
    public async Task AddOCIStreaming_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIStreaming("TestContainerHealthy", options =>
                {
                    options.StreamId = _container.StreamId;
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<StreamAdminClient>(_ => _container.CreateClient(x => new StreamAdminClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIStreaming_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddOCIStreaming("TestContainerDegraded", options =>
                {
                    options.StreamId = _container.StreamId;
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<StreamAdminClient>(_ => _container.CreateClient(x => new StreamAdminClient(x))), cancellationToken: cancellationToken);

    [Test]
    public async Task AddOCIStreaming_UseOptions_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIStreaming("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.StreamId = _container.StreamId;
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }),
            HealthStatus.Healthy,
            serviceBuilder: services =>
                services.AddKeyedSingleton<StreamAdminClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new StreamAdminClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIStreaming_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIStreaming("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Streaming:TestContainerHealthy:StreamId", _container.StreamId },
                        { "HealthChecks:OCI:Streaming:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<StreamAdminClient>(_ => _container.CreateClient(x => new StreamAdminClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIStreaming_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIStreaming("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:OCI:Streaming:TestContainerDegraded:StreamId", _container.StreamId },
                        { "HealthChecks:OCI:Streaming:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services =>
                services.AddSingleton<StreamAdminClient>(_ => _container.CreateClient(x => new StreamAdminClient(x))),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIStreaming_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIStreaming("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        {
                            "HealthChecks:OCI:Streaming:TestContainerWithKeyedServiceHealthy:StreamId",
                            _container.StreamId
                        },
                        { "HealthChecks:OCI:Streaming:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:OCI:Streaming:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<StreamAdminClient>("test-key", (_, _) =>
                    _container.CreateClient(x => new StreamAdminClient(x))
                ),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOCIStreaming_UseOptions_WhenStreamDoesNotExist_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOCIStreaming("TestContainerWhenStreamDoesNotExistUnhealthy", options =>
                {
                    options.StreamId = "invalid";
                    options.Timeout = 10000;
                }),
            HealthStatus.Unhealthy,
            serviceBuilder: services =>
                services.AddSingleton<StreamAdminClient>(_ => _container.CreateClient(x => new StreamAdminClient(x))),
            cancellationToken: cancellationToken
        );
}
