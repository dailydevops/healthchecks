namespace NetEvolve.HealthChecks.Tests.Unit.Elasticsearch;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.Tests.Unit.Internals;

[TestGroup(nameof(Elasticsearch))]
public sealed class ElasticsearchCertificateValidationTests
{
    [Test]
    [Arguments(false, HealthStatus.Unhealthy)]
    [Arguments(true, HealthStatus.Healthy)]
    public async Task CheckHealthAsync_WhenCertificateIsUntrusted_ShouldRequireOptIn(
        bool allowInsecureCertificates,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = new SelfSignedHttpsServer();
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddElasticsearch("test", options =>
            {
                options.Mode = ElasticsearchClientCreationMode.UsernameAndPassword;
                options.ConnectionStrings.Add(server.Address.ToString());
                options.Username = "user";
                options.Password = "synthetic";
                options.AllowInsecureCertificates = allowInsecureCertificates;
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(expectedStatus);
    }
}
