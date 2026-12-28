namespace NetEvolve.HealthChecks.Tests.Unit.Azure.Blobs;

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Blobs;

[TestGroup($"{nameof(Azure)}.{nameof(Blobs)}")]
public sealed class ClientCreationConcurrencyTests
{
    [Test]
    public async Task GetBlobServiceClient_WhenCalledConcurrently_ShouldCreateSingleClient(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        const int callers = 4;
        var created = 0;
        var options = new BlobServiceAvailableOptions
        {
            Mode = BlobClientCreationMode.ConnectionString,
            ConnectionString = "UseDevelopmentStorage=true",
            ConfigureClientOptions = clientOptions =>
            {
                _ = Interlocked.Increment(ref created);
                // Keeps the creation running while the other callers arrive.
                Thread.Sleep(100);
            },
        };
        var clientCreation = new ClientCreation();
        await using var serviceProvider = new ServiceCollection().BuildServiceProvider();
        using var barrier = new Barrier(callers);

        // Act
        var clients = await Task.WhenAll(
            Enumerable
                .Range(0, callers)
                .Select(_ =>
                    Task.Factory.StartNew(
                        () =>
                        {
                            barrier.SignalAndWait(cancellationToken);
                            return clientCreation.GetBlobServiceClient("test", options, serviceProvider);
                        },
                        cancellationToken,
                        TaskCreationOptions.LongRunning,
                        TaskScheduler.Default
                    )
                )
        );

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(created).IsEqualTo(1);
            _ = await Assert.That(clients.Distinct().Count()).IsEqualTo(1);
        }
    }
}
