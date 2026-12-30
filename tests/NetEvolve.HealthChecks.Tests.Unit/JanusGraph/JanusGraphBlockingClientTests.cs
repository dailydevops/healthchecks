namespace NetEvolve.HealthChecks.Tests.Unit.JanusGraph;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.JanusGraph;

[TestGroup(nameof(JanusGraph))]
public sealed class JanusGraphBlockingClientTests
{
    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenClientBlocksAndCallerCancels_ReturnsPromptly(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var client = new BlockingGremlinClient();

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IGremlinClient>(client)
            .AddHealthChecks()
            .AddJanusGraph("Test", options => options.Timeout = 50);
        await using var provider = services.BuildServiceProvider();

        using var callerSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var reportTask = provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(callerSource.Token);
        var isEntered = await client.Entered.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        await callerSource.CancelAsync();

        var firstCompleted = await Task.WhenAny(reportTask, Task.Delay(TimeSpan.FromSeconds(3), cancellationToken));
        var isReturnedPromptly = ReferenceEquals(firstCompleted, reportTask);

        client.Release();
        var isLeft = await client.Left.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        _ = await Assert
            .That(async () => await reportTask.WaitAsync(cancellationToken))
            .Throws<OperationCanceledException>();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(isEntered).IsTrue();
            _ = await Assert.That(isLeft).IsTrue();
            _ = await Assert.That(isReturnedPromptly).IsTrue();
        }
    }

    /// <summary>
    /// Blocks the calling thread like the synchronous reconnect back-off in the connection pool of Gremlin.Net.
    /// </summary>
    private sealed class BlockingGremlinClient : IGremlinClient
    {
        private readonly ManualResetEventSlim _release = new ManualResetEventSlim();

        public SemaphoreSlim Entered { get; } = new SemaphoreSlim(0);

        public SemaphoreSlim Left { get; } = new SemaphoreSlim(0);

        public void Release() => _release.Set();

        public Task<ResultSet<T>> SubmitAsync<T>(
            RequestMessage requestMessage,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = Entered.Release();

            // The token is ignored on purpose, the back-off of Gremlin.Net does not observe it either.
            _ = _release.Wait(TimeSpan.FromSeconds(10), CancellationToken.None);
            _ = Left.Release();

            return Task.FromResult(new ResultSet<T>([], new Dictionary<string, object>()));
        }

        public void Dispose()
        {
            _release.Dispose();
            Entered.Dispose();
            Left.Dispose();
        }
    }
}
