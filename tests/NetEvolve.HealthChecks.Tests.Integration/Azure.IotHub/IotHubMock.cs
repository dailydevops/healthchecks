namespace NetEvolve.HealthChecks.Tests.Integration.Azure.IotHub;

using System;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using global::Azure.Core;
using Microsoft.Azure.Devices;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

public sealed class IotHubMock : WireMockServer
{
    private const string HostName = "test-hub.azure-devices.net";

    // Only correctly signed requests and tokens for Azure IoT Hub are answered.
    private const string Mappings = """
        {
          "mappings": [
            {
              "request": {
                "method": "GET",
                "urlPath": "/statistics/service",
                "headers": {
                  "Host": { "equalTo": "test-hub.azure-devices.net" },
                  "Authorization": {
                    "matches": "SharedAccessSignature sr=test-hub\\.azure-devices\\.net&sig=[^&]+&se=[0-9]+&skn=service"
                  }
                }
              },
              "response": { "status": 200, "jsonBody": { "connectedDeviceCount": 0 } }
            },
            {
              "request": {
                "method": "GET",
                "urlPath": "/statistics/service",
                "headers": { "Authorization": { "equalTo": "Bearer https://iothubs.azure.net/.default" } }
              },
              "response": { "status": 200, "jsonBody": { "connectedDeviceCount": 0 } }
            },
            {
              "priority": 10,
              "request": { "urlPattern": ".*" },
              "response": { "status": 401, "jsonBody": { "Message": "ErrorCode:IotHubUnauthorizedAccess;Unauthorized" } }
            }
          ]
        }
        """;

    public IotHubMock()
        : base(Mappings) { }

    internal ServiceClient CreateClient(string policy = "service") =>
        Redirect(
            ServiceClient.CreateFromConnectionString(
                $"HostName={HostName};SharedAccessKeyName={policy};SharedAccessKey=dGVzdA=="
            )
        );

    // The token contains the requested scope, so the server can check it.
    internal ServiceClient CreateClientWithToken() =>
        Redirect(
            ServiceClient.Create(
                HostName,
                DelegatedTokenCredential.Create(
                    (context, _) => new AccessToken(context.Scopes[0], DateTimeOffset.UtcNow.AddHours(1))
                )
            )
        );

    // The client has no option to replace the transport.
    private ServiceClient Redirect(ServiceClient client)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var helper = typeof(ServiceClient).GetField("_httpClientHelper", flags)!.GetValue(client)!;

        foreach (var field in helper.GetType().GetFields(flags).Where(x => x.FieldType == typeof(HttpClient)))
        {
            using var original = (HttpClient)field.GetValue(helper)!;
#pragma warning disable CA2000 // Dispose objects before losing scope, the ServiceClient disposes it
            var redirected = new HttpClient(Handler, disposeHandler: false) { BaseAddress = original.BaseAddress };
#pragma warning restore CA2000
            foreach (var header in original.DefaultRequestHeaders)
            {
                _ = redirected.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
            }

            field.SetValue(helper, redirected);
        }

        return client;
    }
}
