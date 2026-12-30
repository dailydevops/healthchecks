namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Kusto;

using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Data;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using global::Kusto.Data.Common;
using global::Kusto.Data.Exceptions;
using global::Kusto.Data.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Kusto;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup($"{nameof(Azure)}.{nameof(Kusto)}")]
public sealed class KustoAvailableHealthCheckTests
{
    private const string TestName = "Test";

    [Test]
    public async Task GetQueryProvider_WhenCalledTwice_ReusesQueryProviderUntilDisposed()
    {
        // Arrange
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(KustoAvailableHealthCheck);
        await using var serviceProvider = new ServiceCollection()
            .AddOptions()
            .AddSingleton<KustoAvailableHealthCheck>()
            .BuildServiceProvider();
        using var healthCheck = serviceProvider.GetRequiredService<KustoAvailableHealthCheck>();
        var getQueryProvider = type.GetMethod("GetQueryProvider", flags)!;
        var queryProviders = (ICollection)type.GetField("_queryProviders", flags)!.GetValue(healthCheck)!;
        var options = new KustoAvailableOptions { ClusterUri = new Uri("http://localhost:8080") };

        // Act
        var first = getQueryProvider.Invoke(healthCheck, ["Test", options]);
        var second = getQueryProvider.Invoke(healthCheck, ["test", options]);
        var other = getQueryProvider.Invoke(healthCheck, ["Other", options]);
        var countBeforeDispose = queryProviders.Count;
        ((IDisposable)healthCheck).Dispose();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(ReferenceEquals(first, second)).IsTrue();
            _ = await Assert.That(ReferenceEquals(first, other)).IsFalse();
            _ = await Assert.That(countBeforeDispose).IsEqualTo(2);
            _ = await Assert.That(queryProviders.Count).IsEqualTo(0);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenConnectionIsRefused_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var endpoint = new RefusedEndpoint();

        // Act
        var entry = await HealthCheckRunner.RunAsync(
            healthChecks => healthChecks.AddKustoAvailability("Test", options =>
                {
                    options.ConnectionString = endpoint.Address;
                    options.Timeout = 10_000;
                }),
            cancellationToken
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsTypeOf<KustoClientException>();
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenOnlyConnectionStringNamesDatabase_ShouldUseThatDatabase(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var provider = await RunProbeAsync(databaseName: null, cancellationToken);

        _ = await Assert.That(provider.UsedDatabase).IsEqualTo("Samples");
    }

    [Test]
    public async Task CheckHealthAsync_WhenDatabaseIsConfigured_ShouldNotSendManagementCommand(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var provider = await RunProbeAsync("Telemetry", cancellationToken);

        using (Assert.Multiple())
        {
            _ = await Assert.That(provider.UsedDatabase).IsEqualTo("Telemetry");
            _ = await Assert.That(provider.UsedManagementCommand).IsFalse();
        }
    }

    private static async Task<RecordingQueryProvider> RunProbeAsync(
        string? databaseName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var serviceProvider = new ServiceCollection()
            .AddOptions()
            .Configure<KustoAvailableOptions>(TestName, options =>
            {
                options.ConnectionString = "https://cluster.example.net/Samples;Fed=true";
                options.DatabaseName = databaseName;
                options.Timeout = 10_000;
            })
            .AddSingleton<KustoAvailableHealthCheck>()
            .BuildServiceProvider();
        var healthCheck = serviceProvider.GetRequiredService<KustoAvailableHealthCheck>();

        using var queryProvider = new RecordingQueryProvider();
        var cache =
            (ConcurrentDictionary<string, ICslQueryProvider>)
                typeof(KustoAvailableHealthCheck)
                    .GetField("_queryProviders", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(healthCheck)!;
        cache[TestName] = queryProvider;

        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, healthCheck, HealthStatus.Unhealthy, null),
        };
        _ = await healthCheck.CheckHealthAsync(context, cancellationToken);

        return queryProvider;
    }

    private sealed class RecordingQueryProvider : ICslQueryProvider
    {
        // The real provider takes this value from the connection string.
        public string DefaultDatabaseName { get; set; } = "Samples";

        public string? UsedDatabase { get; private set; }

        public bool UsedManagementCommand { get; private set; }

        public Task<IDataReader> ExecuteQueryAsync(
            string databaseName,
            string query,
            ClientRequestProperties properties,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            UsedDatabase = databaseName;
            // Kusto management commands start with a dot, ordinary queries never do.
            UsedManagementCommand = query.TrimStart().StartsWith('.');

            return Task.FromResult<IDataReader>(null!);
        }

        public IDataReader ExecuteQuery(string databaseName, string query, ClientRequestProperties properties) =>
            throw new NotSupportedException();

        public IDataReader ExecuteQuery(string query, ClientRequestProperties properties) =>
            throw new NotSupportedException();

        public IDataReader ExecuteQuery(string query) => throw new NotSupportedException();

        public Task<ProgressiveDataSet> ExecuteQueryV2Async(
            string databaseName,
            string query,
            ClientRequestProperties properties,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public void Dispose()
        {
            // Nothing to release.
        }
    }
}
