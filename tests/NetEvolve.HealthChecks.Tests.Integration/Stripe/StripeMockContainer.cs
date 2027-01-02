namespace NetEvolve.HealthChecks.Tests.Integration.Stripe;

using System;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class StripeMockContainer : IAsyncInitializer, IAsyncDisposable
{
    /// <summary>
    /// The placeholder key from the documentation of <c>stripe-mock</c>. It is not a key of a Stripe account.
    /// </summary>
    public const string ApiKey = "sk_test_123";

    private const int HttpPort = 12111;

    private readonly IContainer _container = new ContainerBuilder( /*dockerimage*/
        "stripe/stripe-mock:v0.208.0"
    )
        .WithPortBinding(HttpPort, true)
        .WithLogger(NullLogger.Instance)
        .WithWaitStrategy(
            Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(r =>
                    r.ForPort(HttpPort).ForPath("/v1/balance").WithHeader("Authorization", $"Bearer {ApiKey}")
                )
        )
        .Build();

#pragma warning disable S5332 // Using clear-text protocols is insecure
    public Uri Endpoint => new($"http://{_container.Hostname}:{_container.GetMappedPublicPort(HttpPort)}");
#pragma warning restore S5332 // Using clear-text protocols is insecure

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
