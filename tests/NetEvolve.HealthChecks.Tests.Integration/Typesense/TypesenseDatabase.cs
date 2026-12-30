namespace NetEvolve.HealthChecks.Tests.Integration.Typesense;

using System;
using System.Threading.Tasks;
using global::Typesense;
using global::Typesense.Setup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Typesense;
using TUnit.Core.Interfaces;

public sealed class TypesenseDatabase : IAsyncInitializer, IAsyncDisposable
{
    private readonly TypesenseContainer _container = new TypesenseBuilder(
        /*dockerimage*/"typesense/typesense:28.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    private ServiceProvider _serviceProvider = default!;

    public ITypesenseClient CreateClient() => _serviceProvider.GetRequiredService<ITypesenseClient>();

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync().ConfigureAwait(false);
        await _container.DisposeAsync().ConfigureAwait(false);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        var address = new Uri(_container.GetBaseAddress());
        _serviceProvider = new ServiceCollection()
            .AddTypesenseClient(config =>
            {
                config.ApiKey = TypesenseBuilder.DefaultApiKey;
                config.Nodes = [new Node(address.Host, $"{address.Port}", address.Scheme)];
            })
            .BuildServiceProvider();
    }
}
