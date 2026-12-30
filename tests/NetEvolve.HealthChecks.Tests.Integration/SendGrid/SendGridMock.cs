namespace NetEvolve.HealthChecks.Tests.Integration.SendGrid;

using System;
using System.Text;
using System.Threading.Tasks;
using global::SendGrid;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

public sealed class SendGridMock : IAsyncInitializer, IAsyncDisposable
{
    // Simulated keys, they are only known to the mock server.
    internal const string ValidKey = "valid";
    internal const string ReadOnlyKey = "readonly";
    internal const string InvalidKey = "invalid";

    private const int Port = 8080;

    // The responses match those of https://api.sendgrid.com/v3/scopes.
    private const string Mappings = """
        {
          "mappings": [
            {
              "request": {
                "method": "GET",
                "urlPath": "/v3/scopes",
                "headers": { "Authorization": { "equalTo": "Bearer valid" } }
              },
              "response": { "status": 200, "jsonBody": { "scopes": ["mail.send", "user.profile.read"] } }
            },
            {
              "request": {
                "method": "GET",
                "urlPath": "/v3/scopes",
                "headers": { "Authorization": { "equalTo": "Bearer readonly" } }
              },
              "response": { "status": 200, "jsonBody": { "scopes": ["user.profile.read"] } }
            },
            {
              "priority": 10,
              "request": { "urlPath": "/v3/scopes" },
              "response": {
                "status": 401,
                "jsonBody": { "errors": [{ "field": null, "message": "unauthorized" }] }
              }
            }
          ]
        }
        """;

    private readonly IContainer _container = new ContainerBuilder(
        /*dockerimage*/"wiremock/wiremock:3.13.3"
    )
        .WithPortBinding(Port, true)
        .WithResourceMapping(Encoding.UTF8.GetBytes(Mappings), FilePath.Of("/home/wiremock/mappings/scopes.json"))
        .WithWaitStrategy(
            Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(x => x.ForPort(Port).ForPath("/__admin/health"))
        )
        .WithLogger(NullLogger.Instance)
        .Build();

    public ISendGridClient CreateClient(string apiKey = ValidKey) =>
        new SendGridClient(
            new SendGridClientOptions
            {
                ApiKey = apiKey,
                Host = $"http://{_container.Hostname}:{_container.GetMappedPublicPort(Port)}",
            }
        );

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync() => await _container.StartAsync().ConfigureAwait(false);
}
