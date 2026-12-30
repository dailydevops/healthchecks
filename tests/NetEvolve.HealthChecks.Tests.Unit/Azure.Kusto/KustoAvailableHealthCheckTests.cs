namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Kusto;

using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Kusto;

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
}
