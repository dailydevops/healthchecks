namespace NetEvolve.HealthChecks.Tests.Integration.Temporal;

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Temporalio.Client;
using Testcontainers.Temporal;
using TUnit.Core.Interfaces;

public sealed class TemporalServer : IAsyncInitializer, IAsyncDisposable
{
    private readonly TemporalContainer _container = new TemporalBuilder(
        /*dockerimage*/"temporalio/temporal:1.11.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    public ITemporalClient CreateClient() =>
        TemporalClient.CreateLazy(new TemporalClientConnectOptions(_container.GetGrpcAddress()));

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
