namespace NetEvolve.HealthChecks.Tests.Unit.Azure.IotHub;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using Microsoft.Azure.Devices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.IotHub;

[TestGroup($"{nameof(Azure)}.{nameof(IotHub)}")]
public sealed class IotHubTokenAcquisitionTests
{
    [Test]
    [Timeout(15_000)]
    [Arguments(60, 1)]
    [Arguments(10.5, 3)] // The client itself renews when less than 10 minutes remain
    public async Task CheckHealthAsync_WhenProbedRepeatedly_ShouldRenewTokenOnlyCloseToExpiry(
        double lifetimeInMinutes,
        int expectedTokens,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var credential = new FakeTokenCredential { Lifetime = TimeSpan.FromMinutes(lifetimeInMinutes) };
        using var handler = new StatisticsHandler();
        await using var serviceProvider = BuildServiceProvider(credential, Timeout.Infinite, handler);
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();

        // Act
        var statuses = new List<HealthStatus>();
        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await healthCheckService.CheckHealthAsync(cancellationToken)).Status);
        }

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(statuses.TrueForAll(status => status == HealthStatus.Healthy)).IsTrue();
            _ = await Assert.That(handler.Authorizations.Count).IsEqualTo(3);
            _ = await Assert.That(handler.Authorizations.TrueForAll(IsExpectedToken)).IsTrue();
            _ = await Assert.That(credential.AsynchronousCalls).IsEqualTo(expectedTokens);
            _ = await Assert.That(credential.SynchronousCalls).IsEqualTo(0);
        }

        // The token of the fake contains the requested scope.
        static bool IsExpectedToken(string? value) =>
            string.Equals(value, "Bearer https://iothubs.azure.net/.default", StringComparison.Ordinal);
    }

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenTokenIsSlow_ShouldReturnDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var credential = new FakeTokenCredential { Delay = TimeSpan.FromSeconds(2) };
        using var handler = new StatisticsHandler();
        await using var serviceProvider = BuildServiceProvider(credential, 500, handler);

        // Act
        var report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Degraded);
    }

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenCanceledDuringTokenRequest_ShouldCancelTokenRequest(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var credential = new FakeTokenCredential { Delay = Timeout.InfiniteTimeSpan, OnRequested = source.Cancel };
        using var handler = new StatisticsHandler();
        await using var serviceProvider = BuildServiceProvider(credential, Timeout.Infinite, handler);
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();

        // Act
        _ = await Assert
            .That(async () => await healthCheckService.CheckHealthAsync(source.Token))
            .Throws<OperationCanceledException>();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(credential.AsynchronousCalls).IsEqualTo(1);
            _ = await Assert.That(credential.LastCancellationToken.IsCancellationRequested).IsTrue();
        }
    }

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenTokenRequestFails_ShouldReturnUnhealthyAndRecover(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var credential = new FakeTokenCredential { Fails = true };
        using var handler = new StatisticsHandler();
        await using var serviceProvider = BuildServiceProvider(credential, Timeout.Infinite, handler);
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();

        // Act
        var failed = await healthCheckService.CheckHealthAsync(cancellationToken);
        credential.Fails = false;
        var recovered = await healthCheckService.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(failed.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(recovered.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(credential.SynchronousCalls).IsEqualTo(0);
        }
    }

    [Test]
    public async Task GetTokenAsync_WhenRefreshed_ShouldReturnCachedToken(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var credential = new FakeTokenCredential();
        var cached = new CachedTokenCredential(credential);
        await cached.RefreshAsync(cancellationToken);

        // Act
        var token = await cached.GetTokenAsync(default, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(token.Token).IsEqualTo("https://iothubs.azure.net/.default");
            _ = await Assert.That(credential.AsynchronousCalls).IsEqualTo(1);
        }
    }

    private static ServiceProvider BuildServiceProvider(
        TokenCredential credential,
        int timeout,
        StatisticsHandler handler
    )
    {
        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(credential);
        _ = services
            .AddHealthChecks()
            .AddAzureIotHub("test", options =>
            {
                options.Mode = ClientCreationMode.DefaultAzureCredentials;
                options.HostName = "unit-test.azure-devices.net";
                options.Timeout = timeout;
            });
        var serviceProvider = services.BuildServiceProvider();
        RedirectClient(serviceProvider, handler);
        return serviceProvider;
    }

    // Neither the health check nor the ServiceClient has an option to replace the transport.
    private static void RedirectClient(ServiceProvider serviceProvider, StatisticsHandler handler)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var options = serviceProvider.GetRequiredService<IOptionsMonitor<IotHubAvailableOptions>>().Get("test");
        var client = typeof(IotHubAvailableHealthCheck)
            .GetMethod("GetClient", flags)!
            .Invoke(serviceProvider.GetRequiredService<IotHubAvailableHealthCheck>(), ["test", options]);
        var helper = typeof(ServiceClient).GetField("_httpClientHelper", flags)!.GetValue(client)!;

        foreach (var field in helper.GetType().GetFields(flags).Where(x => x.FieldType == typeof(HttpClient)))
        {
            using var original = (HttpClient)field.GetValue(helper)!;
#pragma warning disable CA2000 // Dispose objects before losing scope, the ServiceClient disposes it
            field.SetValue(
                helper,
                new HttpClient(handler, disposeHandler: false) { BaseAddress = original.BaseAddress }
            );
#pragma warning restore CA2000
        }
    }

    private sealed class StatisticsHandler : HttpMessageHandler
    {
        public List<string?> Authorizations { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            Authorizations.Add(request.Headers.GetValues("Authorization").Single());
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent("""{ "connectedDeviceCount": 0 }""", Encoding.UTF8, "application/json"),
                }
            );
        }
    }

    private sealed class FakeTokenCredential : TokenCredential
    {
        public int AsynchronousCalls { get; private set; }

        public int SynchronousCalls { get; private set; }

        public TimeSpan Delay { get; init; }

        public bool Fails { get; set; }

        public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(1);

        public CancellationToken LastCancellationToken { get; private set; }

        public Action? OnRequested { get; init; }

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SynchronousCalls++;
            return CreateToken(requestContext);
        }

        public override async ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            AsynchronousCalls++;
            LastCancellationToken = cancellationToken;
            OnRequested?.Invoke();
            await Task.Delay(Delay, cancellationToken);
            return CreateToken(requestContext);
        }

        private AccessToken CreateToken(TokenRequestContext requestContext) =>
            Fails
                ? throw new InvalidOperationException("Simulated token failure.")
                : new AccessToken(requestContext.Scopes[0], TimeProvider.System.GetUtcNow() + Lifetime);
    }
}
