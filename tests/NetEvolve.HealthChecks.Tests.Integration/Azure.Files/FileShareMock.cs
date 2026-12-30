namespace NetEvolve.HealthChecks.Tests.Integration.Azure.Files;

using System;
using global::Azure.Core.Pipeline;
using global::Azure.Storage;
using global::Azure.Storage.Files.Shares;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

public sealed class FileShareMock : WireMockServer
{
    internal const string AccountName = "testaccount";
    internal const string AccountKey = "dGVzdGtleQ==";
    internal const string ServiceUri = "https://testaccount.file.core.windows.net/";

    // Only correctly signed requests are answered. A token must be issued for Azure Storage and needs the intent.
    private const string Mappings = """
        {
          "mappings": [
            {
              "request": {
                "method": "GET",
                "urlPath": "/test-share",
                "queryParameters": { "restype": { "equalTo": "share" } },
                "headers": {
                  "Host": { "equalTo": "testaccount.file.core.windows.net" },
                  "Authorization": { "matches": "SharedKey testaccount:[A-Za-z0-9+/]{43}=" }
                }
              },
              "response": { "status": 200, "headers": { "ETag": "\"0x1\"", "x-ms-share-quota": "1" } }
            },
            {
              "request": {
                "method": "GET",
                "urlPath": "/test-share",
                "queryParameters": { "restype": { "equalTo": "share" }, "sig": { "equalTo": "valid" } },
                "headers": { "Authorization": { "absent": true } }
              },
              "response": { "status": 200, "headers": { "ETag": "\"0x1\"", "x-ms-share-quota": "1" } }
            },
            {
              "request": {
                "method": "GET",
                "urlPath": "/test-share",
                "queryParameters": { "restype": { "equalTo": "share" } },
                "headers": {
                  "Authorization": { "equalTo": "Bearer https://storage.azure.com/.default" },
                  "x-ms-file-request-intent": { "equalTo": "backup" }
                }
              },
              "response": { "status": 200, "headers": { "ETag": "\"0x1\"", "x-ms-share-quota": "1" } }
            },
            {
              "request": {
                "method": "GET",
                "urlPath": "/missing-share",
                "queryParameters": { "restype": { "equalTo": "share" } }
              },
              "response": { "status": 404, "headers": { "x-ms-error-code": "ShareNotFound" } }
            },
            {
              "priority": 10,
              "request": { "urlPattern": ".*" },
              "response": { "status": 403, "headers": { "x-ms-error-code": "AuthenticationFailed" } }
            }
          ]
        }
        """;

    public FileShareMock()
        : base(Mappings) { }

    internal void Configure(ShareClientOptions options) => options.Transport = new HttpClientTransport(HttpClient);

    internal ShareServiceClient CreateClient()
    {
        var options = new ShareClientOptions();
        Configure(options);

        return new ShareServiceClient(
            new Uri(ServiceUri),
            new StorageSharedKeyCredential(AccountName, AccountKey),
            options
        );
    }
}
