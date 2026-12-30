namespace NetEvolve.HealthChecks.Tests.Unit.OpenSearch;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OpenSearch;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup(nameof(OpenSearch))]
public sealed class OpenSearchNodeFailoverTests
{
    [Test]
    public async Task CheckHealthAsync_WhenFirstNodeIsDown_ShouldUseTheSecondNode(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var secondNode = await LocalHttpServer.StartAsync(_ => Task.CompletedTask, cancellationToken);
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddHealthChecks()
            .AddOpenSearch("Test", options =>
            {
                options.Mode = OpenSearchClientCreationMode.UsernameAndPassword;
                options.ConnectionStrings.Add("http://127.0.0.1:1");
                options.ConnectionStrings.Add(secondNode.GetAddress());
                options.Timeout = Timeout.Infinite;
            });
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
    }
}
