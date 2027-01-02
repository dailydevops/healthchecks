namespace NetEvolve.HealthChecks.Azure.DataLake;

using System;
using global::Azure.Identity;
using global::Azure.Storage.Files.DataLake;

/// <summary>
/// Describes the mode used to create the <see cref="DataLakeServiceClient"/>.
/// </summary>
public enum DataLakeClientCreationMode
{
    /// <summary>
    /// The <see cref="DataLakeServiceClient"/> is loading the preregistered instance from the <see cref="IServiceProvider"/>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// The <see cref="DataLakeServiceClient"/> is created using the <see cref="DefaultAzureCredential"/>.
    /// </summary>
    DefaultAzureCredentials = 1,

    /// <summary>
    /// The <see cref="DataLakeServiceClient"/> is created using the <see cref="DataLakeFileSystemAvailableOptions.ConnectionString"/>.
    /// </summary>
    ConnectionString = 2,

    /// <summary>
    /// The <see cref="DataLakeServiceClient"/> is created using the <see cref="DataLakeFileSystemAvailableOptions.AccountName"/>
    /// and <see cref="DataLakeFileSystemAvailableOptions.AccountKey"/>. As well as the <see cref="DataLakeFileSystemAvailableOptions.ServiceUri"/>.
    /// </summary>
    SharedKey = 3,

    /// <summary>
    /// The <see cref="DataLakeServiceClient"/> is created using the <see cref="DataLakeFileSystemAvailableOptions.ServiceUri"/>.
    /// </summary>
    AzureSasCredential = 4,
}
