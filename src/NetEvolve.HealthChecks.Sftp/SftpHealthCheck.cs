namespace NetEvolve.HealthChecks.Sftp;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Renci.SshNet;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SftpOptions))]
internal sealed partial class SftpHealthCheck
{
    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SftpOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (isTimelyResponse, exists) = await ProbeAsync(options, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!exists)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The configured path does not exist.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private static async Task<bool> ProbeAsync(SftpOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var privateKey = string.IsNullOrWhiteSpace(options.PrivateKeyPath)
            ? null
            : new PrivateKeyFile(options.PrivateKeyPath, options.PrivateKeyPassphrase);
        using var client = privateKey is null
            ? new SftpClient(options.Host!, options.Port, options.Username!, options.Password!)
            : new SftpClient(options.Host!, options.Port, options.Username!, privateKey);

        // By default, the client waits without a limit for the answers of the SFTP subsystem.
        client.OperationTimeout = TimeSpan.FromMilliseconds(
            Math.Max(options.Timeout, client.ConnectionInfo.Timeout.TotalMilliseconds)
        );

        // Without a handler, the client trusts every host key.
        client.HostKeyReceived += (_, args) =>
            args.CanTrust = options.AllowUntrustedHostKey || IsTrusted(args.FingerPrintSHA256, options);

        await client.ConnectAsync(cancellationToken).ConfigureAwait(false);

        return string.IsNullOrWhiteSpace(options.Path)
            || await client.ExistsAsync(options.Path, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsTrusted(string fingerprint, SftpOptions options)
    {
        const string prefix = "SHA256:";
        var expected = options.HostKeyFingerprint!.Trim();
        expected = expected.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? expected[prefix.Length..]
            : expected;

        return string.Equals(expected.TrimEnd('='), fingerprint.TrimEnd('='), StringComparison.Ordinal);
    }
}
