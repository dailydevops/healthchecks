namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Elastic.Clients.Elasticsearch;
using global::OpenSearch.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using NetEvolve.HealthChecks.ArangoDb;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.OpenSearch;
using NetEvolve.HealthChecks.Seq;

public sealed class OwnedClientDisposalTests
{
    [Test]
    [Timeout(15_000)]
    [Arguments("ArangoDb")]
    [Arguments("Seq")]
    public async Task Dispose_WhenCheckCreatedTheClient_ShouldCloseItsConnection(
        string package,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var requests = 0;
        using var connectionClosed = new SemaphoreSlim(0);

        var builder = WebApplication.CreateSlimBuilder();
        _ = builder.Logging.ClearProviders();
        _ = builder.WebHost.ConfigureKestrel(kestrel =>
            kestrel.Listen(IPAddress.Loopback, 0, listen =>
                listen.Use(next =>
                    async connection =>
                    {
                        await next(connection);
                        _ = connectionClosed.Release();
                    }
                )
            )
        );
        await using var server = builder.Build();
        server.Run(async context =>
        {
            _ = Interlocked.Increment(ref requests);
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                package == "Seq"
                    ? """{"Product":"Seq","Version":"1.0.0","Links":{}}"""
                    : """{"result":[1],"hasMore":false,"error":false,"code":201}""",
                context.RequestAborted
            );
        });
        await server.StartAsync(cancellationToken);
        var address = server.GetAddress();

        // Act
        await CheckAndDisposeAsync(healthChecks => _ = package == "Seq" ? healthChecks.AddSeq("Test", options =>
                        {
                            options.Mode = SeqClientCreationMode.ServerUrl;
                            options.ServerUrl = new Uri(address);
                            options.Timeout = 10_000;
                        }) : healthChecks.AddArangoDb("Test", options =>
                        {
                            options.Mode = ArangoDbClientCreationMode.Internal;
                            options.TransportAddress = address;
                            options.Timeout = 10_000;
                        }), cancellationToken);
        var isClosed = await connectionClosed.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(Volatile.Read(ref requests)).IsGreaterThan(0);
            _ = await Assert.That(isClosed).IsTrue();
        }
    }

    [Test]
    [Arguments(ElasticsearchClientCreationMode.UsernameAndPassword, true)]
    [Arguments(ElasticsearchClientCreationMode.ServiceProvider, false)]
    public async Task Dispose_WhenElasticsearchClientWasUsed_ShouldDisposeOnlyItsOwnSettings(
        ElasticsearchClientCreationMode mode,
        bool expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        ElasticsearchClient? usedClient = null;
        using var settings = new ElasticsearchClientSettings(new Uri("http://localhost"));

        // Act
        await CheckAndDisposeAsync(
            healthChecks =>
            {
                _ = healthChecks.Services.AddSingleton(new ElasticsearchClient(settings));
                _ = healthChecks.AddElasticsearch("Test", options =>
                {
                    options.Mode = mode;
                    options.ConnectionStrings.Add("http://localhost");
                    options.CommandAsync = (client, _) =>
                    {
                        usedClient = client;
                        return Task.FromResult(true);
                    };
                });
            },
            cancellationToken
        );

        // Assert
        _ = await Assert.That(IsDisposed(usedClient!.ElasticsearchClientSettings.BootstrapLock)).IsEqualTo(expected);
    }

    [Test]
    [Arguments(OpenSearchClientCreationMode.UsernameAndPassword, true)]
    [Arguments(OpenSearchClientCreationMode.ServiceProvider, false)]
    public async Task Dispose_WhenOpenSearchClientWasUsed_ShouldDisposeOnlyItsOwnSettings(
        OpenSearchClientCreationMode mode,
        bool expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        OpenSearchClient? usedClient = null;
        using var settings = new ConnectionSettings(new Uri("http://localhost"));

        // Act
        await CheckAndDisposeAsync(
            healthChecks =>
            {
                _ = healthChecks.Services.AddSingleton(new OpenSearchClient(settings));
                _ = healthChecks.AddOpenSearch("Test", options =>
                {
                    options.Mode = mode;
                    options.ConnectionStrings.Add("http://localhost");
                    options.CommandAsync = (client, _) =>
                    {
                        usedClient = client;
                        return Task.FromResult(true);
                    };
                });
            },
            cancellationToken
        );

        // Assert
        _ = await Assert.That(IsDisposed(usedClient!.ConnectionSettings.BootstrapLock)).IsEqualTo(expected);
    }

    private static async Task CheckAndDisposeAsync(
        Action<IHealthChecksBuilder> configure,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var services = new ServiceCollection();
        configure(
            services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()).AddHealthChecks()
        );
        await using var provider = services.BuildServiceProvider();

        _ = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
    }

    private static bool IsDisposed(SemaphoreSlim semaphore)
    {
        try
        {
            _ = semaphore.AvailableWaitHandle;
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }
}
