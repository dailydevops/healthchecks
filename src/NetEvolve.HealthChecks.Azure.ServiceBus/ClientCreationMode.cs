namespace NetEvolve.HealthChecks.Azure.ServiceBus;

using System;
using global::Azure.Messaging.ServiceBus;

/// <summary>
/// Describes the mode to create or retrieve the Service Bus client.
/// </summary>
public enum ClientCreationMode
{
    /// <summary>
    /// The default mode. The preregistered <c>ServiceBusAdministrationClient</c>, or <see cref="ServiceBusClient"/> in peek mode, is loaded from the <see cref="IServiceProvider"/>.
    /// </summary>
    ServiceProvider = 0,

    /// <summary>
    /// Provides a default set of Azure Active Directory (AAD) credentials for authenticating with Azure services.
    /// </summary>
    DefaultAzureCredentials,

    /// <summary>
    /// Gets or sets the connection string used to establish a connection to the database.
    /// </summary>
    ConnectionString,
}
