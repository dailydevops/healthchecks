namespace NetEvolve.HealthChecks.Stripe;

using System;

/// <summary>
/// Options for <see cref="StripeHealthCheck"/>.
/// </summary>
public sealed record StripeOptions
{
    /// <summary>
    /// Gets or sets how the client is obtained. Default is <see cref="ClientMode.ServiceProvider"/>.
    /// </summary>
    public ClientMode ClientMode { get; set; }

    /// <summary>
    /// Gets or sets the key used to resolve the <c>IStripeClient</c> from the service provider.
    /// </summary>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the endpoint of the service. If it is not set, the client uses the endpoint of Stripe.
    /// </summary>
    /// <remarks>Set it for a mock of the API, for example <c>stripe-mock</c>. The API key is sent to this endpoint. It is used in the mode <see cref="ClientMode.ApiKey"/> only.</remarks>
    public Uri? Endpoint { get; set; }

    /// <summary>
    /// Gets or sets the API key. It is required in the mode <see cref="ClientMode.ApiKey"/>.
    /// </summary>
    /// <remarks>Load the key from a secret store. Do not keep it in a configuration file that is part of the source code.</remarks>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the health check. Default is 5000 ms.
    /// </summary>
    public int Timeout { get; set; } = 5000;

    /// <inheritdoc />
    // The generated implementation of a record prints every property, which would write the API key to logs.
    public override string ToString() => nameof(StripeOptions);
}
