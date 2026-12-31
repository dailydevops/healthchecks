namespace NetEvolve.HealthChecks.Tests.Unit.Neo4j;

using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using global::Neo4j.Driver;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Neo4j;

#pragma warning disable CA2000 // the driver is a stand-in without resources

[TestGroup(nameof(Neo4j))]
public sealed class Neo4jSessionTests
{
    [Test]
    public async Task CheckHealthAsync_WhenAccessModeNotConfigured_OpensWriteSession(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var config = await OpenSessionAsync(_ => { }, cancellationToken);

        _ = await Assert.That(config.DefaultAccessMode).IsEqualTo(AccessMode.Write);
    }

    [Test]
    public async Task CheckHealthAsync_WhenReadAccessModeConfigured_OpensReadSession(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var config = await OpenSessionAsync(o => o.DefaultAccessMode = AccessMode.Read, cancellationToken);

        _ = await Assert.That(config.DefaultAccessMode).IsEqualTo(AccessMode.Read);
    }

    private static async Task<SessionConfig> OpenSessionAsync(
        Action<Neo4jOptions> options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var driver = DispatchProxy.Create<IDriver, Neo4jDriverProxy>();
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton(driver)
            .AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(
                new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()
            )
            .AddHealthChecks()
            .AddNeo4j("Test", o =>
            {
                o.Timeout = 10_000;
                options(o);
            });
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);

        return ((Neo4jDriverProxy)(object)driver).SessionConfig!;
    }
}
