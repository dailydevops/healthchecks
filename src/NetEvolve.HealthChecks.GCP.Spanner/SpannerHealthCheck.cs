namespace NetEvolve.HealthChecks.GCP.Spanner;

using System.Threading;
using System.Threading.Tasks;
using Google.Cloud.Spanner.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SpannerOptions))]
internal sealed partial class SpannerHealthCheck
{
    /// <summary>
    /// The default sql command.
    /// </summary>
    public const string DefaultCommand = "SELECT 1";

    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
#pragma warning disable IDE0060 // The generated code passes this parameter
        HealthStatus failureStatus,
#pragma warning restore IDE0060
        SpannerOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = new SpannerConnection(options.ConnectionString);

        // Spanner rejects ExecuteNonQuery for queries. The command opens the connection itself.
        using var command = connection.CreateSelectCommand(options.Command);
        var (isTimelyResponse, _) = await command
            .ExecuteScalarAsync(cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        return HealthCheckState(isTimelyResponse, name);
    }
}
