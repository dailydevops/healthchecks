namespace NetEvolve.HealthChecks.Tests.Unit.JanusGraph;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.JanusGraph;

[TestGroup(nameof(JanusGraph))]
public sealed class JanusGraphForceIndexTests
{
    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenServerRejectsGraphScans_ReturnsHealthy(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var client = new ForceIndexGremlinClient();

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IGremlinClient>(client)
            .AddHealthChecks()
            .AddJanusGraph("Test", options => options.Timeout = 10_000);
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Entries["Test"].Exception).IsNull();
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
        }
    }

    /// <summary>
    /// Answers like a server with <c>query.force-index=true</c>, which rejects traversals without an index condition.
    /// </summary>
    private sealed class ForceIndexGremlinClient : IGremlinClient
    {
        public Task<ResultSet<T>> SubmitAsync<T>(
            RequestMessage requestMessage,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (
                requestMessage.Arguments.TryGetValue("gremlin", out var script)
                && script is string text
                && text.StartsWith("g.V().", StringComparison.Ordinal)
            )
            {
                return Task.FromException<ResultSet<T>>(
                    new InvalidOperationException("No suitable index found and graph scans are disabled.")
                );
            }

            return Task.FromResult(new ResultSet<T>([], new Dictionary<string, object>()));
        }

        public void Dispose()
        {
            // Nothing to dispose, required by the interface.
        }
    }
}
