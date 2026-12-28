namespace NetEvolve.HealthChecks.Tests.Unit.QuestDB;

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.QuestDB;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using TUnit.Mocks;

[TestGroup(nameof(QuestDB))]
public sealed class QuestDBHealthCheckTests
{
    private const string TestName = nameof(QuestDB);

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<QuestDBOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new QuestDBHealthCheck(serviceProvider, optionsMonitor);

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, default);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<QuestDBOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new QuestDBHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };
        var cancelledToken = new CancellationToken(true);

        // Act
        var result = await check.CheckHealthAsync(context, cancelledToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Cancellation requested.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenOptionsAreNull_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<QuestDBOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new QuestDBHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Missing configuration.");
        }
    }

    [Test]
    [Arguments(HttpStatusCode.OK, HealthStatus.Healthy)]
    [Arguments(HttpStatusCode.InternalServerError, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenResponseHasBody_ShouldDisposeResponseWithoutReadingBody(
        HttpStatusCode statusCode,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var content = new TrackingHttpContent();
        using var handler = new StubHttpMessageHandler(statusCode, content);
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services.AddHttpClient(TestName).ConfigurePrimaryHttpMessageHandler(() => handler);
        _ = services
            .AddHealthChecks()
            .AddQuestDB(TestName, options =>
            {
                options.StatusUri = "http://localhost/ping";
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(content.IsRead).IsFalse();
            _ = await Assert.That(content.IsDisposed).IsTrue();
        }
    }
}
