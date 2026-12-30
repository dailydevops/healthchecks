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
public sealed class ClickHouseSessionTests
{
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CheckHealthAsync_WhenProbedRepeatedly_ShouldNotLeaveConnectionsOpen(
        bool useSession,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var openConnections = 0;
        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.ConfigureKestrel(kestrel =>
            kestrel.Listen(IPAddress.Loopback, 0, listen =>
                listen.Use(next =>
                    async connection =>
                    {
                        _ = Interlocked.Increment(ref openConnections);
                        try
                        {
                            await next(connection);
                        }
                        finally
                        {
                            _ = Interlocked.Decrement(ref openConnections);
                        }
                    }
                )
            )
        );
        await using var server = builder.Build();
        server.Run(async context =>
        {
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
                options.ConnectionString = $"Host=127.0.0.1;Port={port};Compression=false;UseSession={useSession}";
                options.Timeout = Timeout.Infinite;
            });
        await using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var status = HealthStatus.Healthy;
        for (var i = 0; i < 4; i++)
        {
            var report = await service
                .CheckHealthAsync(cancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(3), cancellationToken);
            status = report.Status < status ? report.Status : status;
        }

        // The server notices a closed connection with a short delay. One shared, reused connection is fine.
        for (var i = 0; i < 20 && Volatile.Read(ref openConnections) > 1; i++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }

        var remainingConnections = Volatile.Read(ref openConnections);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(remainingConnections).IsLessThanOrEqualTo(1);
        }
    }
}
