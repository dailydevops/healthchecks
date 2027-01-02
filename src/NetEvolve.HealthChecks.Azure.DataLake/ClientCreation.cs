namespace NetEvolve.HealthChecks.Azure.DataLake;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using global::Azure;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Storage;
using global::Azure.Storage.Files.DataLake;
using Microsoft.Extensions.DependencyInjection;

internal class ClientCreation
{
    private readonly ConcurrentDictionary<string, DataLakeServiceClient> _serviceClients = new(
        StringComparer.OrdinalIgnoreCase
    );

    internal DataLakeServiceClient GetDataLakeServiceClient<TOptions>(
        string name,
        TOptions options,
        IServiceProvider serviceProvider
    )
        where TOptions : class, IDataLakeOptions
    {
        if (options.Mode == DataLakeClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<DataLakeServiceClient>()
                : serviceProvider.GetRequiredKeyedService<DataLakeServiceClient>(options.KeyedService);
        }

        lock (_serviceClients)
        {
            return _serviceClients.GetOrAdd(
                name,
                static (_, state) => CreateDataLakeServiceClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    internal static DataLakeServiceClient CreateDataLakeServiceClient<TOptions>(
        TOptions options,
        IServiceProvider serviceProvider
    )
        where TOptions : class, IDataLakeOptions
    {
        DataLakeClientOptions? clientOptions = null;
        if (options.ConfigureClientOptions is not null)
        {
            clientOptions = new DataLakeClientOptions();
            options.ConfigureClientOptions(clientOptions);
        }

#pragma warning disable IDE0010 // Add missing cases
        switch (options.Mode)
        {
            case DataLakeClientCreationMode.DefaultAzureCredentials:
                var tokenCredential = serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential();
                return new DataLakeServiceClient(options.ServiceUri, tokenCredential, clientOptions);
            case DataLakeClientCreationMode.ConnectionString:
                return new DataLakeServiceClient(options.ConnectionString, clientOptions);
            case DataLakeClientCreationMode.SharedKey:
                var sharedKeyCredential = new StorageSharedKeyCredential(options.AccountName, options.AccountKey);
                return new DataLakeServiceClient(options.ServiceUri, sharedKeyCredential, clientOptions);
            case DataLakeClientCreationMode.AzureSasCredential:
                var datalakeUriBuilder = new DataLakeUriBuilder(options.ServiceUri) { Sas = null };
                var azureSasCredential = new AzureSasCredential(options.ServiceUri!.Query);

                return new DataLakeServiceClient(datalakeUriBuilder.ToUri(), azureSasCredential, clientOptions);
            default:
                throw new UnreachableException($"Invalid client creation mode `{options.Mode}`.");
        }
#pragma warning restore IDE0010 // Add missing cases
    }
}
