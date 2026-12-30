namespace NetEvolve.HealthChecks.Tests.Unit.Typesense;

using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using global::Typesense;
using global::Typesense.Setup;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Typesense;

[TestGroup(nameof(Typesense))]
public sealed class NodeStateTests
{
    [Test]
    [Arguments(true, HealthStatus.Healthy)]
    [Arguments(false, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenNodeReportsState_ShouldReturnExpectedStatus(
        bool ok,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new StaticHandler(ok);
        using var httpClient = new HttpClient(handler);
        var config = Options.Create(new Config([new Node("localhost", "8108", "http")], "test"));
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<ITypesenseClient>(new TypesenseClient(config, httpClient))
            .AddHealthChecks()
            .AddTypesense("Test", options => options.Timeout = 10_000);
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(expected);
            _ = await Assert.That(report.Entries["Test"].Exception).IsNull();
        }
    }

    private sealed class StaticHandler(bool ok) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new HttpResponseMessage { Content = JsonContent.Create(new { ok }) });
    }
}
