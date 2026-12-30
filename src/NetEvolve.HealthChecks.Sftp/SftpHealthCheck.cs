namespace NetEvolve.HealthChecks.Sftp;

using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using Renci.SshNet;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SftpOptions))]
internal sealed partial class SftpHealthCheck : IDisposable
{
    private readonly ConcurrentDictionary<string, CachedPrivateKey> _privateKeys = new(
        StringComparer.OrdinalIgnoreCase
    );

    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SftpOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (isTimelyResponse, exists) = await Task.Run(
                () => ProbeAsync(name, options, cancellationToken),
                cancellationToken
            )
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (!exists)
        {
            return HealthCheckUnhealthy(failureStatus, name, "The configured path does not exist.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    private async Task<bool> ProbeAsync(string name, SftpOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var privateKey = string.IsNullOrWhiteSpace(options.PrivateKeyPath)
            ? null
            : await GetPrivateKeyAsync(name, options, cancellationToken).ConfigureAwait(false);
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

    internal async Task<PrivateKeyFile> GetPrivateKeyAsync(
        string name,
        SftpOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Compares the content, because the time stamp of a link does not change together with its target.
        var content = await File.ReadAllBytesAsync(options.PrivateKeyPath!, cancellationToken).ConfigureAwait(false);
        if (
            _privateKeys.TryGetValue(name, out var cached)
            && string.Equals(cached.Passphrase, options.PrivateKeyPassphrase, StringComparison.Ordinal)
            && content.AsSpan().SequenceEqual(cached.Content)
        )
        {
            return cached.PrivateKey;
        }

        using var stream = new MemoryStream(content);
        var privateKey = new PrivateKeyFile(stream, options.PrivateKeyPassphrase);

        // A concurrent probe can still use the replaced key, so it is left to the garbage collector.
        _privateKeys[name] = new CachedPrivateKey(content, options.PrivateKeyPassphrase, privateKey);

        return privateKey;
    }

    void IDisposable.Dispose()
    {
        foreach (var cached in _privateKeys.Values)
        {
            cached.PrivateKey.Dispose();
        }

        _privateKeys.Clear();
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

    private sealed record CachedPrivateKey(byte[] Content, string? Passphrase, PrivateKeyFile PrivateKey);
}
