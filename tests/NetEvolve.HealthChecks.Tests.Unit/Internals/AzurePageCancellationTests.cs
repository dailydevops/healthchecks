namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using global::Azure.Core;
using global::Azure.Core.Pipeline;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.HealthChecks.Azure.Blobs;
using NetEvolve.HealthChecks.Azure.DigitalTwin;
using NetEvolve.HealthChecks.Azure.KeyVault;
using NetEvolve.HealthChecks.Azure.Queues;
using NetEvolve.HealthChecks.Azure.Tables;

public sealed class AzurePageCancellationTests
{
    private const string TestName = "Test";
    private const string StorageConnectionString = "UseDevelopmentStorage=true";
    private const int ProbeTimeout = 30_000;

    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(10);

    [Test]
    [Arguments("BlobService")]
    [Arguments("DigitalTwin")]
    [Arguments("KeyVaultSecret")]
    [Arguments("QueueService")]
    [Arguments("TableClient")]
    [Arguments("TableService")]
    public async Task CheckHealthAsync_WhenCanceledDuringPageRequest_ShouldReportTheCancellation(
        string check,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new PendingHandler();
        using var httpClient = new HttpClient(handler);
        using var probeCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using var serviceProvider = CreateServiceProvider(check, httpClient);
        var service = serviceProvider.GetRequiredService<HealthCheckService>();
        Exception? exception;

        // Act
        try
        {
            var probe = service.CheckHealthAsync(probeCancellation.Token);
            await handler.WaitForRequestAsync(cancellationToken);
            await probeCancellation.CancelAsync();
            exception = (await probe.WaitAsync(_limit, cancellationToken)).Entries[TestName].Exception;
        }
        catch (OperationCanceledException ex)
        {
            // Also correct: the check lets the cancellation through instead of reporting it.
            exception = ex;
        }
        finally
        {
            handler.Release();
        }

        // Assert
        _ = await Assert.That(exception).IsAssignableTo<OperationCanceledException>();
    }

    private static ServiceProvider CreateServiceProvider(string check, HttpClient httpClient)
    {
        void ConfigureClient(ClientOptions options)
        {
            options.Transport = new HttpClientTransport(httpClient);
            options.Retry.MaxRetries = 0;
        }

        var services = new ServiceCollection();
        var healthChecks = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<TokenCredential>(new FakeTokenCredential())
            .AddHealthChecks();
        _ = check switch
        {
            "BlobService" => healthChecks.AddBlobServiceAvailability(TestName, options =>
            {
                options.Mode = BlobClientCreationMode.ConnectionString;
                options.ConnectionString = StorageConnectionString;
                options.ConfigureClientOptions = ConfigureClient;
                options.Timeout = ProbeTimeout;
            }),
            "DigitalTwin" => healthChecks.AddAzureDigitalTwin(TestName, options =>
            {
                options.Mode = ClientCreationMode.DefaultAzureCredentials;
                options.ServiceUri = new Uri("https://unit-test.local");
                options.ConfigureClientOptions = ConfigureClient;
                options.Timeout = ProbeTimeout;
            }),
            "KeyVaultSecret" => healthChecks.AddKeyVaultSecretAvailability(TestName, options =>
            {
                options.Mode = KeyVaultClientCreationMode.DefaultAzureCredentials;
                options.VaultUri = new Uri("https://unit-test.local");
                options.ConfigureClientOptions = ConfigureClient;
                options.Timeout = ProbeTimeout;
            }),
            "QueueService" => healthChecks.AddQueueServiceAvailability(TestName, options =>
            {
                options.Mode = QueueClientCreationMode.ConnectionString;
                options.ConnectionString = StorageConnectionString;
                options.ConfigureClientOptions = ConfigureClient;
                options.Timeout = ProbeTimeout;
            }),
            "TableClient" => healthChecks.AddTableClientAvailability(TestName, options =>
            {
                options.Mode = TableClientCreationMode.ConnectionString;
                options.ConnectionString = StorageConnectionString;
                options.TableName = "test";
                options.ConfigureClientOptions = ConfigureClient;
                options.Timeout = ProbeTimeout;
            }),
            "TableService" => healthChecks.AddTableServiceAvailability(TestName, options =>
            {
                options.Mode = TableClientCreationMode.ConnectionString;
                options.ConnectionString = StorageConnectionString;
                options.ConfigureClientOptions = ConfigureClient;
                options.Timeout = ProbeTimeout;
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(check), check, "Unknown check."),
        };

        return services.BuildServiceProvider();
    }

    private sealed class FakeTokenCredential : TokenCredential
    {
        private static readonly AccessToken _token = new("test", DateTimeOffset.MaxValue);

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            _token;

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken
        ) => ValueTask.FromResult(_token);
    }

    // Keeps the request pending after the cancellation, so that the page enumerator is still running.
#pragma warning disable VSTHRD003 // The sources complete with asynchronous continuations, so there is no deadlock
    private sealed class PendingHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task WaitForRequestAsync(CancellationToken cancellationToken) =>
            _started.Task.WaitAsync(_limit, cancellationToken);

        public void Release() => _ = _released.TrySetResult();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            _ = _started.TrySetResult();
            await _released.Task;

            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }
    }
#pragma warning restore VSTHRD003
}
