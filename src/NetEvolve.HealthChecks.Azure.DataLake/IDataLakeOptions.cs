namespace NetEvolve.HealthChecks.Azure.DataLake;

using System;
using global::Azure.Storage.Files.DataLake;

internal interface IDataLakeOptions
{
    string? KeyedService { get; }

    Uri? ServiceUri { get; }

    string? ConnectionString { get; }

    string? AccountName { get; }

    string? AccountKey { get; }

    DataLakeClientCreationMode? Mode { get; }

    Action<DataLakeClientOptions>? ConfigureClientOptions { get; }

    int Timeout { get; }
}
