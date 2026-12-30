namespace NetEvolve.HealthChecks.Tests.Integration.Azure.DigitalTwin;

using System;
using global::Azure.Core;
using global::Azure.Core.Pipeline;
using global::Azure.DigitalTwins.Core;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

public sealed class DigitalTwinMock : WireMockServer
{
    internal const string ServiceUri = "https://test-instance.api.weu.digitaltwins.azure.net";

    // Only requests for a single model with a token for Azure Digital Twins are answered.
    private const string Mappings = """
        {
          "mappings": [
            {
              "request": {
                "method": "GET",
                "urlPath": "/models",
                "headers": {
                  "Host": { "equalTo": "test-instance.api.weu.digitaltwins.azure.net" },
                  "Authorization": { "equalTo": "Bearer https://digitaltwins.azure.net/.default" },
                  "max-items-per-page": { "equalTo": "1" }
                }
              },
              "response": { "status": 200, "jsonBody": { "value": [], "nextLink": null } }
            },
            {
              "priority": 10,
              "request": { "urlPattern": ".*" },
              "response": {
                "status": 403,
                "jsonBody": { "error": { "code": "AuthorizationFailed", "message": "Simulated failure." } }
              }
            }
          ]
        }
        """;

    public DigitalTwinMock()
        : base(Mappings) { }

    // The token contains the requested scope, so the server can check it.
    internal static TokenCredential Credential { get; } =
        DelegatedTokenCredential.Create((context, _) => new AccessToken(context.Scopes[0], DateTimeOffset.MaxValue));

    internal static TokenCredential RejectedCredential { get; } =
        DelegatedTokenCredential.Create((_, _) => new AccessToken("rejected", DateTimeOffset.MaxValue));

    internal void Configure(DigitalTwinsClientOptions options) =>
        options.Transport = new HttpClientTransport(HttpClient);

    internal DigitalTwinsClient CreateClient()
    {
        var options = new DigitalTwinsClientOptions();
        Configure(options);

        return new DigitalTwinsClient(new Uri(ServiceUri), Credential, options);
    }
}
