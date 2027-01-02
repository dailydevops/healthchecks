namespace NetEvolve.HealthChecks.Tests.Unit.Pinecone;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Pinecone;

[TestGroup(nameof(Pinecone))]
public sealed class PineconeMissingClientTests
{
    [Test]
    public async Task CheckHealthAsync_WhenOnlyEndpointIsConfigured_ShouldReportInvalidOptions(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["HealthChecks:Pinecone:Test:Endpoint"] = "http://localhost:8080",
                    ["HealthChecks:Pinecone:Test:IndexName"] = "test",
                    ["HealthChecks:Pinecone:Test:Timeout"] = "5000",
                }
            )
            .Build();
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(configuration).AddHealthChecks().AddPinecone("Test");
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        var entry = report.Entries["Test"];
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception is OptionsValidationException).IsTrue();
            _ = await Assert.That(entry.Exception?.Message).Contains("ClientMode.ApiKey", StringComparison.Ordinal);
        }
    }
}
