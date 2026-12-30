namespace NetEvolve.HealthChecks.Tests.Integration.SendGrid;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::SendGrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.SendGrid;

[TestGroup(nameof(SendGrid))]
[TestGroup("Z05TestGroup")]
[ClassDataSource<SendGridMock>(Shared = SharedType.PerClass)]
public sealed class SendGridHealthCheckTests : HealthCheckTestBase
{
    private readonly SendGridMock _container;

    public SendGridHealthCheckTests(SendGridMock container) => _container = container;

    [Test]
    public async Task AddSendGrid_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSendGrid("TestContainerHealthy", options =>
                {
                    options.Timeout = 10000;
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddSingleton<ISendGridClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddSendGrid_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSendGrid("TestContainerDegraded", options =>
                {
                    options.Timeout = 0;
                }), HealthStatus.Degraded, serviceBuilder: services => services.AddSingleton<ISendGridClient>(_ => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddSendGrid_UseOptions_WithKeyedService_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(healthChecks => healthChecks.AddSendGrid("TestContainerWithKeyedServiceHealthy", options =>
                {
                    options.Timeout = 10000;
                    options.KeyedService = "test-key";
                }), HealthStatus.Healthy, serviceBuilder: services => services.AddKeyedSingleton<ISendGridClient>("test-key", (_, _) => _container.CreateClient()), cancellationToken: cancellationToken);

    [Test]
    public async Task AddSendGrid_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSendGrid("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:SendGrid:TestContainerHealthy:Timeout", "10000" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ISendGridClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSendGrid_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSendGrid("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:SendGrid:TestContainerDegraded:Timeout", "0" },
                    }
                ),
            serviceBuilder: services => services.AddSingleton<ISendGridClient>(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSendGrid_UseConfiguration_WithKeyedService_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddSendGrid("TestContainerWithKeyedServiceHealthy"),
            HealthStatus.Healthy,
            config =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>(StringComparer.Ordinal)
                    {
                        { "HealthChecks:SendGrid:TestContainerWithKeyedServiceHealthy:Timeout", "10000" },
                        { "HealthChecks:SendGrid:TestContainerWithKeyedServiceHealthy:KeyedService", "test-key" },
                    }
                ),
            serviceBuilder: services =>
                services.AddKeyedSingleton<ISendGridClient>("test-key", (_, _) => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddSendGrid_WhenKeyIsRejected_Unhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await RunAndVerify(
            healthChecks => healthChecks.AddSendGrid("TestContainerUnhealthy", options => options.Timeout = 10_000),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton(_ => _container.CreateClient(SendGridMock.InvalidKey)),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task AddSendGrid_WhenKeyMustNotSendMails_Unhealthy(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await RunAndVerify(
            healthChecks => healthChecks.AddSendGrid("TestContainerUnhealthy", options => options.Timeout = 10_000),
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton(_ => _container.CreateClient(SendGridMock.ReadOnlyKey)),
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public Task AddSendGrid_WhenRealService_Healthy(CancellationToken cancellationToken = default) =>
        RunRealServiceAsync("SENDGRID_API_KEY", HealthStatus.Healthy, cancellationToken);

    [Test]
    public Task AddSendGrid_WhenRealServiceAndKeyMustNotSendMails_Unhealthy(
        CancellationToken cancellationToken = default
    ) => RunRealServiceAsync("SENDGRID_API_KEY_WITHOUT_MAIL_SEND", HealthStatus.Unhealthy, cancellationToken);

    private async Task RunRealServiceAsync(
        string variable,
        HealthStatus expectedStatus,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var apiKey = Environment.GetEnvironmentVariable(variable);
        Skip.When(string.IsNullOrWhiteSpace(apiKey), $"The environment variable {variable} is not set.");

        await RunAndVerify(
            healthChecks => healthChecks.AddSendGrid("TestRealService", options => options.Timeout = 30_000),
            expectedStatus,
            serviceBuilder: services => services.AddSingleton<ISendGridClient>(_ => new SendGridClient(apiKey)),
            cancellationToken: cancellationToken
        );
    }
}
