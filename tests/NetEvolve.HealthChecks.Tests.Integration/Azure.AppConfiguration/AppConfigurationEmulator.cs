namespace NetEvolve.HealthChecks.Tests.Integration.Azure.AppConfiguration;

using System;
using System.Threading.Tasks;
using Floci.Testcontainers.Az;
using global::Azure.Data.AppConfiguration;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

public sealed class AppConfigurationEmulator : IAsyncInitializer, IAsyncDisposable
{
    private readonly FlociAzContainer _container = new FlociAzBuilder(
        /*dockerimage*/"floci/floci-az:0.20.0"
    )
        .WithLogger(NullLogger.Instance)
        .Build();

    internal const string Key = "test-key";
    internal const string Label = "test-label";

    public ConfigurationClient CreateClient() =>
        new ConfigurationClient(
            $"Endpoint={_container.GetEndpoint()}/{_container.AccountName}-appconfig;Id={_container.AccountName};Secret={_container.AccountKey}"
        );

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        var client = CreateClient();
        _ = await client.SetConfigurationSettingAsync(Key, "value").ConfigureAwait(false);
        _ = await client.SetConfigurationSettingAsync(Key, "value", Label).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);
}
