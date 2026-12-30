namespace NetEvolve.HealthChecks.Tests.Unit.ClickHouse;

using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.ClickHouse;

[TestGroup(nameof(ClickHouse))]
public sealed class ClickHouseRequestTests
{
    [Test]
    public async Task CheckHealthAsync_WhenCalledRepeatedly_ShouldSendOneQueryPerProbe(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var requests = 0;
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        await using var server = builder.Build();
        server.Run(async context =>
        {
            _ = Interlocked.Increment(ref requests);
            using var reader = new StreamReader(context.Request.Body);
            var query = await reader.ReadToEndAsync(context.RequestAborted);
            if (query.Contains("version()", StringComparison.Ordinal))
            {
                await context.Response.WriteAsync("24.8.1.1\tUTC\n", context.RequestAborted);
            }
        });
        await server.StartAsync(cancellationToken);
        var port = new Uri(server.Urls.First()).Port;

        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddClickHouse("Test", options =>
            {
                options.ConnectionString = $"Host=127.0.0.1;Port={port};Compression=false";
                options.Timeout = Timeout.Infinite;
            });
        await using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        // The first probe may initialize a connection that is kept, so only the second one is counted.
        _ = await service.CheckHealthAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        var requestsBefore = Volatile.Read(ref requests);
        var report = await service
            .CheckHealthAsync(cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        var requestsPerProbe = Volatile.Read(ref requests) - requestsBefore;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(requestsPerProbe).IsEqualTo(1);
        }
    }
}
