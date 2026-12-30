namespace NetEvolve.HealthChecks.Tests.Unit.Vault;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Vault;
using VaultSharp;
using VaultSharp.V1.AuthMethods.AppRole;

/// <summary>
/// The client logs in with an authentication method, which the integration tests do not use.
/// </summary>
[TestGroup(nameof(Vault))]
public sealed class VaultLoginTests
{
    private const string TestName = "Test";
    private const string Active = """{"initialized":true,"sealed":false,"standby":false}""";

    [Test]
    public async Task CheckHealthAsync_WhenFirstLoginFailed_ShouldRecoverWithServer(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new VaultHandler { LoginStatus = HttpStatusCode.ServiceUnavailable };
        await using var provider = CreateProvider(handler);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var failed = await service.CheckHealthAsync(cancellationToken);
        handler.LoginStatus = HttpStatusCode.OK;
        var recovered = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(failed.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(failed.Entries[TestName].Description).IsEqualTo($"{TestName}: The login failed.");
            _ = await Assert.That(failed.Entries[TestName].Exception).IsNotNull();
            _ = await Assert.That(recovered.Status).IsEqualTo(HealthStatus.Healthy);
        }
    }

    [Test]
    [Arguments("""{"initialized":true,"sealed":true,"standby":true}""")]
    [Arguments("""{"initialized":false,"sealed":true,"standby":true}""")]
    public async Task CheckHealthAsync_WhenServerNotReady_ShouldKeepToken(
        string health,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new VaultHandler { Health = health };
        await using var provider = CreateProvider(handler);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var notReady = await service.CheckHealthAsync(cancellationToken);
        handler.Health = Active;
        var ready = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(notReady.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That(notReady.Entries[TestName].Description)
                .IsEqualTo($"{TestName}: The server is sealed or not initialized.");
            _ = await Assert.That(ready.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(handler.Logins).IsEqualTo(1);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenHealthRequestFails_ShouldKeepToken(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new VaultHandler { Health = null };
        await using var provider = CreateProvider(handler);
        var service = provider.GetRequiredService<HealthCheckService>();

        // Act
        var failed = await service.CheckHealthAsync(cancellationToken);
        handler.Health = Active;
        var recovered = await service.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(failed.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(failed.Entries[TestName].Exception).IsTypeOf<HttpRequestException>();
            _ = await Assert.That(recovered.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(handler.Logins).IsEqualTo(1);
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenLoginIsSlow_ShouldReturnDegraded(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new VaultHandler { LoginDelay = TimeSpan.FromMilliseconds(500) };
        await using var provider = CreateProvider(handler, timeout: 50);

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Status).IsEqualTo(HealthStatus.Degraded);
    }

    private static ServiceProvider CreateProvider(VaultHandler handler, int timeout = 10_000)
    {
        var settings = new VaultClientSettings(
            "http://127.0.0.1:8200",
            new AppRoleAuthMethodInfo("test-role", "test-secret-id")
        )
        {
#pragma warning disable CA2000, CA5399 // The handler never opens a connection
            MyHttpClientProviderFunc = _ => new HttpClient(handler, disposeHandler: false),
#pragma warning restore CA2000, CA5399
        };

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IVaultClient>(new VaultClient(settings));
        _ = services.AddHealthChecks().AddVault(TestName, options => options.Timeout = timeout);

        return services.BuildServiceProvider();
    }

    private sealed class VaultHandler : HttpMessageHandler
    {
        public HttpStatusCode LoginStatus { get; set; } = HttpStatusCode.OK;

        public TimeSpan LoginDelay { get; init; }

        public int Logins { get; private set; }

        /// <summary>
        /// Gets or sets the answer to a health request. Without a value, the request fails.
        /// </summary>
        public string? Health { get; set; } = Active;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (request.RequestUri!.AbsolutePath.EndsWith("/login", StringComparison.Ordinal))
            {
                Logins++;
                await Task.Delay(LoginDelay, cancellationToken);

                return CreateResponse(
                    request,
                    LoginStatus,
                    LoginStatus == HttpStatusCode.OK
                        ? """{"auth":{"client_token":"synthetic","policies":[],"lease_duration":3600}}"""
                        : """{"errors":["Vault is sealed"]}"""
                );
            }

            return CreateResponse(
                request,
                HttpStatusCode.OK,
                Health ?? throw new HttpRequestException("The server is not reachable.")
            );
        }

        private static HttpResponseMessage CreateResponse(
            HttpRequestMessage request,
            HttpStatusCode statusCode,
            string body
        ) =>
            new HttpResponseMessage(statusCode)
            {
                RequestMessage = request,
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
    }
}
