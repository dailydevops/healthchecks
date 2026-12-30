namespace NetEvolve.HealthChecks.Tests.Unit.Apache.Solr;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Apache.Solr;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
using SolrNet.Exceptions;
using TUnit.Mocks;

[TestGroup($"{nameof(Apache)}.{nameof(Solr)}")]
public sealed class SolrHealthCheckTests
{
    private const string TestName = $"{nameof(Apache)}.{nameof(Solr)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<SolrOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new SolrHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<SolrOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new SolrHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<SolrOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        var check = new SolrHealthCheck(serviceProvider, optionsMonitor);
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
    public async Task CheckHealthAsync_WhenCancelledAfterTimeout_ShouldStopWaiting(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // The operating system accepts the connection, but nobody ever answers the request.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var options = new SolrOptions
        {
            CreationMode = ClientCreationMode.Create,
            BaseUrl = $"http://{listener.LocalEndpoint}/solr/core",
            Timeout = 100,
        };
        var optionsMonitor = IOptionsMonitor<SolrOptions>.Mock();
        _ = optionsMonitor.Get(TestName).Returns(options);
        var check = new SolrHealthCheck(IServiceProvider.Mock(), optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cancellation.CancelAfter(TimeSpan.FromSeconds(1));

        // Act
        var probe = check.CheckHealthAsync(context, cancellation.Token);
        var completed = await Task.WhenAny(probe, Task.Delay(TimeSpan.FromSeconds(6), cancellationToken));

        // Assert
        _ = await Assert.That(ReferenceEquals(completed, probe)).IsTrue();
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
        var entry = await HealthCheckRunner.RunAsync(healthChecks => healthChecks.AddSolr(TestName, options =>
                {
                    options.CreationMode = ClientCreationMode.Create;
                    options.BaseUrl = $"{endpoint.Address}/solr/core";
                    options.Timeout = 10_000;
                }), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsTypeOf<SolrConnectionException>();
        }
    }
}
