namespace NetEvolve.HealthChecks.Tests.Unit.Ollama;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Ollama;

[TestGroup(nameof(Ollama))]
public sealed class OllamaMissingClientTests
{
    [Test]
    public async Task CheckHealthAsync_WhenOnlyUriIsConfigured_ShouldReportInvalidOptions(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["HealthChecks:Ollama:Test:Uri"] = "http://localhost:11434",
                    ["HealthChecks:Ollama:Test:Timeout"] = "5000",
                }
            )
            .Build();
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(configuration).AddHealthChecks().AddOllama("Test");
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        var entry = report.Entries["Test"];
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception is OptionsValidationException).IsTrue();
            _ = await Assert.That(entry.Exception?.Message).Contains("ClientMode.ServiceUrl", StringComparison.Ordinal);
        }
    }
}
