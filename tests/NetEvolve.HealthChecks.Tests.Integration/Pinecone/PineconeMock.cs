namespace NetEvolve.HealthChecks.Tests.Integration.Pinecone;

using System;
using System.Text;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// A mock of the control plane of Pinecone.
/// </summary>
/// <remarks>
/// The emulator <c>pinecone-local</c> is not usable. Its description of an index has no <c>vector_type</c>,
/// and the client library requires this property.
/// </remarks>
public sealed class PineconeMock : IAsyncInitializer, IAsyncDisposable
{
    // Simulated key, it is only known to the mock server.
    internal const string ValidKey = "valid";
    internal const string InvalidKey = "invalid";

    internal const string IndexName = "test-index";
    internal const string InitializingIndexName = "initializing-index";

    private const int Port = 8080;

    // The responses match those of https://api.pinecone.io/indexes/{index_name}.
    private const string Mappings = """
        {
          "mappings": [
            {
              "request": {
                "method": "GET",
                "urlPath": "/indexes/test-index",
                "headers": { "Api-Key": { "equalTo": "valid" } }
              },
              "response": {
                "status": 200,
                "jsonBody": {
                  "name": "test-index",
                  "vector_type": "dense",
                  "metric": "cosine",
                  "dimension": 2,
                  "status": { "ready": true, "state": "Ready" },
                  "host": "test-index.svc.example.invalid",
                  "spec": { "serverless": { "region": "us-east-1", "cloud": "aws" } },
                  "deletion_protection": "disabled"
                }
              }
            },
            {
              "request": {
                "method": "GET",
                "urlPath": "/indexes/initializing-index",
                "headers": { "Api-Key": { "equalTo": "valid" } }
              },
              "response": {
                "status": 200,
                "jsonBody": {
                  "name": "initializing-index",
                  "vector_type": "dense",
                  "metric": "cosine",
                  "dimension": 2,
                  "status": { "ready": false, "state": "Initializing" },
                  "host": "initializing-index.svc.example.invalid",
                  "spec": { "serverless": { "region": "us-east-1", "cloud": "aws" } },
                  "deletion_protection": "disabled"
                }
              }
            },
            {
              "priority": 8,
              "request": {
                "method": "GET",
                "urlPathPattern": "/indexes/.*",
                "headers": { "Api-Key": { "equalTo": "valid" } }
              },
              "response": {
                "status": 404,
                "jsonBody": { "status": 404, "error": { "code": "NOT_FOUND", "message": "Resource not found" } }
              }
            },
            {
              "priority": 10,
              "request": { "urlPathPattern": "/indexes/.*" },
              "response": {
                "status": 401,
                "jsonBody": { "status": 401, "error": { "code": "UNAUTHENTICATED", "message": "Invalid API Key" } }
              }
            }
          ]
        }
        """;

    private readonly IContainer _container = new ContainerBuilder(
        /*dockerimage*/"wiremock/wiremock:3.13.3"
    )
        .WithPortBinding(Port, true)
        .WithResourceMapping(Encoding.UTF8.GetBytes(Mappings), FilePath.Of("/home/wiremock/mappings/indexes.json"))
        .WithWaitStrategy(
            Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(x => x.ForPort(Port).ForPath("/__admin/health"))
        )
        .WithLogger(NullLogger.Instance)
        .Build();

#pragma warning disable S5332 // Using clear-text protocols is insecure
    public Uri Endpoint => new($"http://{_container.Hostname}:{_container.GetMappedPublicPort(Port)}");
#pragma warning restore S5332 // Using clear-text protocols is insecure

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
