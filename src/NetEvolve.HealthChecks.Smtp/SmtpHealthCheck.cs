namespace NetEvolve.HealthChecks.Smtp;

using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SmtpOptions))]
internal sealed partial class SmtpHealthCheck
{
    private const int MinimumOperationTimeout = 30_000;

    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        SmtpOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (isTimelyResponse, _) = await ProbeAsync(options, cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }

    // The result makes the timeout wait for the probe, so that a late failure is not lost.
    private static async Task<bool> ProbeAsync(SmtpOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The check waits for the probe, so a server that stops answering must not block it for longer than necessary.
        using var client = new SmtpClient { Timeout = Math.Max(options.Timeout, MinimumOperationTimeout) };
        await client
            .ConnectAsync(options.Host!, options.Port, options.SecureSocketOptions, cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(options.Username))
        {
            await client
                .AuthenticateAsync(options.Username, options.Password!, cancellationToken)
                .ConfigureAwait(false);
        }

        await client.NoOpAsync(cancellationToken).ConfigureAwait(false);
        await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);

        return true;
    }
}
