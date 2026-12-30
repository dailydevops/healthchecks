namespace NetEvolve.HealthChecks.Tests.Unit.Keycloak;

using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Keycloak;

[TestGroup(nameof(Keycloak))]
public sealed class KeycloakLoginTests
{
    private const string TestName = "Test";

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenLoginIsSlow_ShouldBeDegradedWithoutBlockingCaller(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var server = await KeycloakStub.StartAsync(TimeSpan.FromSeconds(4), cancellationToken);
        await using var provider = CreateProvider(server.Address);
        var check = provider.GetRequiredService<KeycloakHealthCheck>();
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, HealthStatus.Unhealthy, null),
        };

        // Act
        var startedAt = TimeProvider.System.GetTimestamp();
        var pending = check.CheckHealthAsync(context, cancellationToken);
        var blocked = TimeProvider.System.GetElapsedTime(startedAt);
        var result = await pending;

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(blocked).IsLessThan(TimeSpan.FromSeconds(2));
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Degraded);
        }
    }

    private static ServiceProvider CreateProvider(string address)
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddKeycloak(TestName, options =>
            {
                options.Mode = KeycloakClientCreationMode.UsernameAndPassword;
                options.BaseAddress = address;
                options.Username = "username";
                options.Password = "password";
                options.Timeout = 1_000;
            });

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Answers token requests with an unsigned token and every other request with the configuration of a realm.
    /// </summary>
    private sealed class KeycloakStub : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private KeycloakStub(WebApplication app) => _app = app;

        public string Address => _app.Urls.First();

        public static async Task<KeycloakStub> StartAsync(TimeSpan loginDelay, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var builder = WebApplication.CreateSlimBuilder();
            _ = builder.Logging.ClearProviders();
            _ = builder.WebHost.UseUrls("http://127.0.0.1:0");
            var stub = new KeycloakStub(builder.Build());
            stub._app.Run(async context =>
            {
                var body = """{"issuer":"http://localhost/realms/master"}""";
                if (context.Request.Path.Value?.EndsWith("/openid-connect/token", StringComparison.Ordinal) == true)
                {
                    await Task.Delay(loginDelay, context.RequestAborted);
                    body = $$"""{"access_token":"{{CreateToken()}}"}""";
                }

                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(body, context.RequestAborted);
            });
            await stub._app.StartAsync(cancellationToken);
            return stub;
        }

        public ValueTask DisposeAsync() => _app.DisposeAsync();

        // An unsigned token that expires in 2100.
        private static string CreateToken() =>
            Encode("""{"alg":"none"}""") + "." + Encode("""{"exp":4102444800}""") + ".";

        private static string Encode(string value) =>
            Convert.ToBase64String(Encoding.ASCII.GetBytes(value)).TrimEnd('=');
    }
}
