namespace NetEvolve.HealthChecks.Azure.ServiceBus;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using global::Azure.Core;
using global::Azure.Identity;
using global::Azure.Messaging.ServiceBus;
using global::Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;

internal sealed class ServiceBusClientFactory
{
    private static readonly ServiceBusClientOptions _clientOptions = new ServiceBusClientOptions();
    private static readonly ServiceBusAdministrationClientOptions _administrationClientOptions =
        new ServiceBusAdministrationClientOptions();

    private readonly ConcurrentDictionary<string, ServiceBusClient> _serviceBusClients = new(
        StringComparer.OrdinalIgnoreCase
    );
    private readonly ConcurrentDictionary<string, ServiceBusAdministrationClient> _serviceBusAdministrationClients =
        new(StringComparer.OrdinalIgnoreCase);

    static ServiceBusClientFactory()
    {
        _clientOptions.RetryOptions.MaxRetries = 0;
        _administrationClientOptions.Retry.MaxRetries = 0;
    }

    internal ServiceBusClient GetClient<TOptions>(string name, TOptions options, IServiceProvider serviceProvider)
        where TOptions : ServiceBusOptionsBase
    {
        if (options.Mode == ClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<ServiceBusClient>()
                : serviceProvider.GetRequiredKeyedService<ServiceBusClient>(options.KeyedService);
        }

        lock (_serviceBusClients)
        {
            return _serviceBusClients.GetOrAdd(
                name,
                static (_, state) => CreateClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    internal ServiceBusAdministrationClient GetAdministrationClient<TOptions>(
        string name,
        TOptions options,
        IServiceProvider serviceProvider
    )
        where TOptions : ServiceBusOptionsBase
    {
        if (options.Mode == ClientCreationMode.ServiceProvider)
        {
            return string.IsNullOrWhiteSpace(options.KeyedService)
                ? serviceProvider.GetRequiredService<ServiceBusAdministrationClient>()
                : serviceProvider.GetRequiredKeyedService<ServiceBusAdministrationClient>(options.KeyedService);
        }

        lock (_serviceBusAdministrationClients)
        {
            return _serviceBusAdministrationClients.GetOrAdd(
                name,
                static (_, state) => CreateAdministrationClient(state.options, state.serviceProvider),
                (options, serviceProvider)
            );
        }
    }

    private static ServiceBusClient CreateClient<TOptions>(TOptions options, IServiceProvider serviceProvider)
        where TOptions : ServiceBusOptionsBase =>
        options.Mode switch
        {
            ClientCreationMode.DefaultAzureCredentials => new ServiceBusClient(
                options.FullyQualifiedNamespace,
                serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential(),
                _clientOptions
            ),
            ClientCreationMode.ConnectionString => new ServiceBusClient(options.ConnectionString, _clientOptions),
            _ => throw new UnreachableException($"Invalid client creation mode `{options.Mode}`."),
        };

    private static ServiceBusAdministrationClient CreateAdministrationClient<TOptions>(
        TOptions options,
        IServiceProvider serviceProvider
    )
        where TOptions : ServiceBusOptionsBase =>
        options.Mode switch
        {
            ClientCreationMode.DefaultAzureCredentials => new ServiceBusAdministrationClient(
                options.FullyQualifiedNamespace,
                serviceProvider.GetService<TokenCredential>() ?? new DefaultAzureCredential(),
                _administrationClientOptions
            ),
            ClientCreationMode.ConnectionString => new ServiceBusAdministrationClient(
                options.ConnectionString,
                _administrationClientOptions
            ),
            _ => throw new UnreachableException($"Invalid client creation mode `{options.Mode}`."),
        };
}
