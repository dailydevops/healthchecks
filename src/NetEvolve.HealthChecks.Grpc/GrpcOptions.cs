namespace NetEvolve.HealthChecks.Grpc;

using System;

/// <summary>
/// Options for <see cref="GrpcHealthCheck"/>.
/// </summary>
public sealed record GrpcOptions
{
    /// <summary>
    /// Gets or sets how the client is obtained. Default is <see cref="ClientMode.ServiceProvider"/>.
    /// </summary>
    public ClientMode ClientMode { get; set; }

    /// <summary>
    /// Gets or sets the key used to resolve the <c>Health.HealthClient</c> from the service provider.
    /// </summary>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the address of the gRPC server. It is required in the mode <see cref="ClientMode.Address"/>.
    /// </summary>
    public Uri? Address { get; set; }

    /// <summary>
    /// Gets or sets the name of the service whose status is requested. Default is an empty string.
    /// </summary>
    /// <remarks>By convention of the protocol, an empty string asks for the status of the whole server.</remarks>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the health check. Default is 5000 ms.
    /// </summary>
    public int Timeout { get; set; } = 5000;
}
