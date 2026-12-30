namespace NetEvolve.HealthChecks.Smtp;

using MailKit.Security;

/// <summary>
/// Represents configuration options for the Smtp health check.
/// </summary>
public sealed record SmtpOptions
{
    /// <summary>
    /// Gets or sets the host name of the mail server.
    /// </summary>
    public string? Host { get; set; }

    /// <summary>
    /// Gets or sets the port of the mail server. Default is 587.
    /// </summary>
    public int Port { get; set; } = 587;

    /// <summary>
    /// Gets or sets how the connection is encrypted. Default is <see cref="SecureSocketOptions.StartTls"/>.
    /// </summary>
    /// <remarks>
    /// Use <see cref="SecureSocketOptions.SslOnConnect"/> for port 465. With <see cref="SecureSocketOptions.None"/> or <see cref="SecureSocketOptions.StartTlsWhenAvailable"/>, credentials can be sent unencrypted.
    /// </remarks>
    public SecureSocketOptions SecureSocketOptions { get; set; } = SecureSocketOptions.StartTls;

    /// <summary>
    /// Gets or sets the user name. The check does not authenticate if it is not set.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
