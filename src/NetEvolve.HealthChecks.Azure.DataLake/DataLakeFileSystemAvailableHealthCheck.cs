namespace NetEvolve.HealthChecks.Azure.DataLake;

using System.Threading;
using System.Threading.Tasks;
using global::Azure;
using global::Azure.Storage.Files.DataLake;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(DataLakeFileSystemAvailableOptions))]
internal sealed partial class DataLakeFileSystemAvailableHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        DataLakeFileSystemAvailableOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clientCreation = _serviceProvider.GetRequiredService<ClientCreation>();
        var serviceClient = clientCreation.GetDataLakeServiceClient(name, options, _serviceProvider);
        var fileSystem = serviceClient.GetFileSystemClient(options.FileSystemName);

        try
        {
            var (isTimelyResponse, _) = await HasPageAsync(fileSystem, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);

            return HealthCheckState(isTimelyResponse, name);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"File system `{options.FileSystemName}` does not exist.");
        }
    }

    // The properties of a file system are served by the Blob endpoint. The list of paths is served by the
    // Data Lake endpoint, which this check is about. An empty file system still returns one empty page.
    // Owns the enumerator, which must not be disposed before `MoveNextAsync` has completed.
    private static async Task<bool> HasPageAsync(DataLakeFileSystemClient client, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

#pragma warning disable CA2007 // Consider calling ConfigureAwait on the awaited task
        await using var enumerator = client
            .GetPathsAsync(cancellationToken: cancellationToken)
            .AsPages(pageSizeHint: 1)
            .GetAsyncEnumerator(cancellationToken);
#pragma warning restore CA2007 // Consider calling ConfigureAwait on the awaited task

        return await enumerator.MoveNextAsync().ConfigureAwait(false);
    }
}
