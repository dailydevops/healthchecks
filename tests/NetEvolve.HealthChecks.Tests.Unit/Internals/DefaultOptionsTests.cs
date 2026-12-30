namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

public sealed class DefaultOptionsTests
{
    // Every check that needs nothing but its registered client.
    private static readonly string[] _checksWithoutMandatoryOptions =
    [
        "Apache.Pulsar",
        "Apache.Solr",
        "ArangoDb",
        "Cassandra",
        "Consul",
        "Couchbase",
        "Dapr",
        "Elasticsearch",
        "GCP.BigQuery",
        "GCP.Firestore",
        "Garnet",
        "IbmMQ",
        "InfluxDB",
        "JanusGraph",
        "Keycloak",
        "Kubernetes",
        "KurrentDb",
        "Meilisearch",
        "Milvus",
        "MongoDb",
        "Mosquitto",
        "NATS",
        "Neo4j",
        "Ollama",
        "OpenSearch",
        "Qdrant",
        "RabbitMQ",
        "RavenDb",
        "Redis",
        "SendGrid",
        "Seq",
        "Temporal",
        "Typesense",
        "Vault",
        "Weaviate",
    ];

    [Test]
    public async Task CheckHealthAsync_WhenOptionsAreDefault_ChecksWithoutMandatoryOptionsAcceptThem(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange, without any client, so that an accepted configuration fails to resolve it
        const string prefix = "NetEvolve.HealthChecks.";
        await using var provider = new ServiceCollection()
            .AddSingleton(typeof(IOptionsMonitor<>), typeof(DefaultOptionsMonitor<>))
            .BuildServiceProvider();
        var types = Assembly
            .GetExecutingAssembly()
            .GetReferencedAssemblies()
            .Where(a => a.Name?.StartsWith(prefix, StringComparison.Ordinal) == true)
            .SelectMany(a => Assembly.Load(a).GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IHealthCheck)));

        // Act
        var accepted = new List<string>();
        foreach (var type in types)
        {
            var check = (IHealthCheck)ActivatorUtilities.CreateInstance(provider, type);
            var context = new HealthCheckContext
            {
                Registration = new HealthCheckRegistration("Test", check, HealthStatus.Unhealthy, null),
            };

            var result = await check.CheckHealthAsync(context, cancellationToken);

            if (!string.Equals(result.Description, "Test: Missing configuration.", StringComparison.Ordinal))
            {
                accepted.Add(type.Namespace![prefix.Length..]);
            }
        }

        // Assert
        _ = await Assert
            .That(string.Join(", ", _checksWithoutMandatoryOptions.Except(accepted, StringComparer.Ordinal)))
            .IsEqualTo(string.Empty);
    }

    [SuppressMessage("Performance", "CA1812", Justification = "Created by the service provider.")]
    private sealed class DefaultOptionsMonitor<TOptions> : IOptionsMonitor<TOptions>
        where TOptions : class, new()
    {
        public TOptions CurrentValue => new();

        public TOptions Get(string? name) => new();

        public IDisposable? OnChange(Action<TOptions, string?> listener) => null;
    }
}
