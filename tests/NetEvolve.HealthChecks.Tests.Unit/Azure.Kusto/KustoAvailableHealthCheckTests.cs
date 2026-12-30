namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Kusto;

using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using global::Kusto.Data.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Kusto;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup($"{nameof(Azure)}.{nameof(Kusto)}")]
public sealed class KustoAvailableHealthCheckTests
{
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
}
