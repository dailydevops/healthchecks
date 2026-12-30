namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NetEvolve.HealthChecks.ArangoDb;
using NetEvolve.HealthChecks.Elasticsearch;
using NetEvolve.HealthChecks.Keycloak;
using NetEvolve.HealthChecks.Meilisearch;
using NetEvolve.HealthChecks.OpenSearch;
using NetEvolve.HealthChecks.Seq;

public sealed class EmptyKeyedServiceTests
{
    private const string TestName = "Test";

    [Test]
    [Arguments("")]
    [Arguments("key")]
    public async Task Validate_WhenClientIsRegisteredForKeyedService_Succeeds(string keyedService)
    {
        // Arrange
        var address = new Uri("http://localhost");
        var configuration = new ConfigurationBuilder().Build();
        IServiceCollection services = new ServiceCollection();
        _ = services
            .AddSingleton(_ => new global::ArangoDBNetStandard.ArangoDBClient(
                global::ArangoDBNetStandard.Transport.Http.HttpApiTransport.UsingNoAuth(address)
            ))
            .AddSingleton(_ => new global::Elastic.Clients.Elasticsearch.ElasticsearchClient(address))
            .AddSingleton(_ => new global::Keycloak.Net.KeycloakClient("http://localhost", "test"))
            .AddSingleton(_ => new global::Meilisearch.MeilisearchClient("http://localhost"))
            .AddSingleton(_ => new global::OpenSearch.Client.OpenSearchClient(address))
            .AddSingleton(_ => new global::Seq.Api.SeqConnection("http://localhost", "test"));
        foreach (var descriptor in services.ToArray())
        {
            services.Add(
                ServiceDescriptor.KeyedSingleton(descriptor.ServiceType, "key", (innerProvider, _) =>
                    descriptor.ImplementationFactory!(innerProvider)
                )
            );
        }

        await using var provider = services.BuildServiceProvider();

        // Act
        var results = new Dictionary<string, ValidateOptionsResult>(StringComparer.Ordinal)
        {
            ["ArangoDb"] = new ArangoDbConfigure(configuration, provider).Validate(
                TestName,
                new ArangoDbOptions { KeyedService = keyedService }
            ),
            ["Elasticsearch"] = new ElasticsearchConfigure(configuration, provider).Validate(
                TestName,
                new ElasticsearchOptions { KeyedService = keyedService }
            ),
            ["Keycloak"] = new KeycloakConfigure(configuration, provider).Validate(
                TestName,
                new KeycloakOptions { KeyedService = keyedService }
            ),
            ["Meilisearch"] = new MeilisearchConfigure(configuration, provider).Validate(
                TestName,
                new MeilisearchOptions { KeyedService = keyedService }
            ),
            ["OpenSearch"] = new OpenSearchConfigure(configuration, provider).Validate(
                TestName,
                new OpenSearchOptions { KeyedService = keyedService }
            ),
            ["Seq"] = new SeqConfigure(configuration, provider).Validate(
                TestName,
                new SeqOptions { KeyedService = keyedService }
            ),
        };

        // Assert
        using (Assert.Multiple())
        {
            foreach (var (package, result) in results)
            {
                _ = await Assert.That($"{package}: {result.FailureMessage}").IsEqualTo($"{package}: ");
            }
        }
    }
}
