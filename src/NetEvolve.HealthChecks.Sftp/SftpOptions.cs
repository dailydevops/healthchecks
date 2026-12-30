namespace NetEvolve.HealthChecks.Sftp;

/// <summary>
/// Represents configuration options for the Sftp health check.
/// </summary>
public sealed record SftpOptions
{
    /// <summary>
    /// Gets or sets the host name of the server.
    /// </summary>
    public string? Host { get; set; }

    /// <summary>
    /// Gets or sets the port of the server. Default is 22.
    /// </summary>
    public int Port { get; set; } = 22;

    /// <summary>
    /// Gets or sets the SHA-256 fingerprint of the host key, with or without the prefix <c>SHA256:</c>.
    /// </summary>
    public string? HostKeyFingerprint { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the server is accepted without verifying its host key. Default is <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// Do not use this in production. The credentials can be sent to an attacker who impersonates the server.
    /// </remarks>
    public bool AllowUntrustedHostKey { get; set; }

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets the path of the private key file. It takes precedence over the password.
    /// </summary>
    public string? PrivateKeyPath { get; set; }

    /// <summary>
    /// Gets or sets the passphrase of the private key file.
    /// </summary>
    public string? PrivateKeyPassphrase { get; set; }

    /// <summary>
    /// Gets or sets the path that must exist on the server.
    /// </summary>
    public string? Path { get; set; }

    /// <summary>
    /// Gets or sets the timeout in milliseconds for executing the healthcheck.
    /// </summary>
    /// <remarks>
    /// The minimum value is -1 (Timeout.Infinite). Default value is 100 milliseconds.
    /// </remarks>
    public int Timeout { get; set; } = 100;
}
