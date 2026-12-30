namespace NetEvolve.HealthChecks.Tests.Integration.Vault;

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Vault;
using TUnit.Core.Interfaces;
using VaultSharp;
using VaultSharp.V1.AuthMethods.Token;

public sealed class VaultDatabase : IAsyncInitializer, IAsyncDisposable
{
    private readonly VaultContainer _container = new VaultBuilder(
        /*dockerimage*/"hashicorp/vault:2.2.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    public IVaultClient CreateClient() =>
        new VaultClient(
            new VaultClientSettings(_container.GetBaseAddress(), new TokenAuthMethodInfo(VaultBuilder.DefaultRootToken))
        );

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
