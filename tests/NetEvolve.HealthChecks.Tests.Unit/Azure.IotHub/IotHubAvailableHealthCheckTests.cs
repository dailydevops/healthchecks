namespace NetEvolve.HealthChecks.Tests.Unit.Azure.IotHub;

using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using Microsoft.Azure.Devices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.IotHub;

[TestGroup($"{nameof(Azure)}.{nameof(IotHub)}")]
public sealed class IotHubAvailableHealthCheckTests
{
    [Test]
    [Arguments(null, true, HealthStatus.Healthy)]
    [Arguments("key", true, HealthStatus.Healthy)]
    [Arguments(null, false, HealthStatus.Unhealthy)]
    public async Task CheckHealthAsync_WhenModeServiceProvider_ReturnsExpected(
        string? key,
        bool isAvailable,
        HealthStatus expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new FakeServiceClient(isAvailable);
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = key is null
            ? services.AddSingleton<ServiceClient>(client)
            : services.AddKeyedSingleton<ServiceClient>(key, client);
        _ = services
            .AddHealthChecks()
            .AddAzureIotHub("test", options =>
            {
                options.Mode = ClientCreationMode.ServiceProvider;
                options.KeyedService = key;
                options.Timeout = Timeout.Infinite;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(expected);
    }

    [Test]
    [Arguments(ClientCreationMode.ConnectionString)]
    [Arguments(ClientCreationMode.DefaultAzureCredentials)]
    public async Task GetClient_WhenCalledTwice_ReusesClientUntilDisposed(ClientCreationMode mode)
    {
        // Arrange
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(IotHubAvailableHealthCheck);
        await using var serviceProvider = new ServiceCollection()
            .AddOptions()
            .AddSingleton(TokenCredential.Mock())
            .AddSingleton<IotHubAvailableHealthCheck>()
            .BuildServiceProvider();
        using var healthCheck = serviceProvider.GetRequiredService<IotHubAvailableHealthCheck>();
        var getClient = type.GetMethod("GetClient", flags)!;
        var clients = (ICollection)type.GetField("_clients", flags)!.GetValue(healthCheck)!;
        var options = new IotHubAvailableOptions
        {
            Mode = mode,
            HostName = "unit-test.azure-devices.net",
            ConnectionString = "HostName=unit-test.azure-devices.net;SharedAccessKeyName=test;SharedAccessKey=dGVzdA==",
        };

        // Act
        var first = getClient.Invoke(healthCheck, ["Test", options]);
        var second = getClient.Invoke(healthCheck, ["test", options]);
        var countBeforeDispose = clients.Count;
        ((IDisposable)healthCheck).Dispose();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(ReferenceEquals(first, second)).IsTrue();
            _ = await Assert.That(countBeforeDispose).IsEqualTo(1);
            _ = await Assert.That(clients.Count).IsEqualTo(0);
        }
    }

    private sealed class FakeServiceClient(bool isAvailable) : ServiceClient
    {
        // The base class fails here, because the parameterless constructor doesn't create any connections.
        protected override void Dispose(bool disposing) => base.Dispose(false);

        public override Task<ServiceStatistics> GetServiceStatisticsAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return isAvailable
                ? Task.FromResult(new ServiceStatistics())
                : Task.FromException<ServiceStatistics>(new InvalidOperationException("Simulated failure."));
        }
    }
}
