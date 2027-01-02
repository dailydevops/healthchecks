namespace NetEvolve.HealthChecks.Azure.DataLake;

using System;
using global::Azure.Storage.Files.DataLake;

/// <summary>
/// Options for the <see cref="DataLakeFileSystemAvailableHealthCheck"/>.
/// </summary>
public sealed record DataLakeFileSystemAvailableOptions : IDataLakeOptions
{
    /// <summary>
    /// Gets or sets the key used to resolve the <c>DataLakeServiceClient</c> from the service provider.
    /// </summary>
    /// <remarks>
    /// Only used in the mode <c>ServiceProvider</c>.
    /// When specified, the health check will resolve the <c>DataLakeServiceClient</c> using <c>IServiceProvider.GetRequiredKeyedService</c>.
    /// When null or empty, the health check will resolve the <c>DataLakeServiceClient</c> using <c>IServiceProvider.GetRequiredService</c>.
    /// </remarks>
    public string? KeyedService { get; set; }

    /// <summary>
    /// Gets or sets the connection string.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the mode to create the client. This value is required.
    /// </summary>
    public DataLakeClientCreationMode? Mode { get; set; }

    /// <summary>
    /// The timeout to use when connecting and executing tasks against database.
    /// </summary>
    public int Timeout { get; set; } = 100;

    /// <summary>
    /// Gets or sets the name of the container.
    /// </summary>
    public string? FileSystemName { get; set; }

    /// <summary>
    /// Gets or sets the service uri.
    /// </summary>
    public Uri? ServiceUri { get; set; }

    /// <summary>
    /// Gets or sets the account name.
    /// </summary>
    public string? AccountName { get; set; }

    /// <summary>
    /// Gets or sets the account key.
    /// </summary>
    public string? AccountKey { get; set; }

    /// <summary>
    /// Gets or sets the lambda to configure the <see cref="DataLakeClientOptions"/>.
    /// </summary>
    public Action<DataLakeClientOptions>? ConfigureClientOptions { get; set; }
}
