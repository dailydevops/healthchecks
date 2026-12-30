namespace NetEvolve.HealthChecks.Tests.Unit.OCI;

using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.HealthChecks.OCI.Functions;
using NetEvolve.HealthChecks.OCI.KeyManagement;
using NetEvolve.HealthChecks.OCI.NoSQL;
using NetEvolve.HealthChecks.OCI.Notifications;
using NetEvolve.HealthChecks.OCI.ObjectStorage;
using NetEvolve.HealthChecks.OCI.Queue;
using NetEvolve.HealthChecks.OCI.Secrets;
using NetEvolve.HealthChecks.OCI.Streaming;
using Oci.Common;
using Oci.Common.Auth;
using Oci.Common.Retry;
using Oci.FunctionsService;
using Oci.KeymanagementService;
using Oci.NosqlService;
using Oci.ObjectstorageService;
using Oci.OnsService;
using Oci.QueueService;
using Oci.StreamingService;
using Oci.VaultService;

/// <summary>
/// Registers the health check of a service, whose client calls a local server.
/// </summary>
internal static class OciHealthCheck
{
    internal static void Add(
        IServiceCollection services,
        string service,
        TcpListener listener,
        int timeout,
        RetryConfiguration? retry = null
    )
    {
        var endpoint = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
        var configuration = new ClientConfiguration { RetryConfiguration = retry };
        var builder = services.AddHealthChecks();
        _ = service switch
        {
            "Functions" => builder.AddOCIFunctions("Test", x => (x.FunctionId, x.Timeout) = ("test", timeout)),
            "KeyManagement" => builder.AddOCIKeyManagement("Test", x => (x.KeyId, x.Timeout) = ("test", timeout)),
            "NoSQL" => builder.AddOCINoSQL("Test", x => (x.TableNameOrId, x.Timeout) = ("test", timeout)),
            "Notifications" => builder.AddOCINotifications("Test", x => (x.TopicId, x.Timeout) = ("test", timeout)),
            "ObjectStorage" => builder.AddOCIObjectStorage("Test", x =>
                (x.NamespaceName, x.BucketName, x.Timeout) = ("test", "test", timeout)
            ),
            "Queue" => builder.AddOCIQueue("Test", x => (x.QueueId, x.Timeout) = ("test", timeout)),
            "Secrets" => builder.AddOCISecrets("Test", x => (x.SecretId, x.Timeout) = ("test", timeout)),
            "Streaming" => builder.AddOCIStreaming("Test", x => (x.StreamId, x.Timeout) = ("test", timeout)),
            _ => throw new ArgumentOutOfRangeException(nameof(service), service, "Unknown service."),
        };

        _ = services
            .AddSingleton(_ => CreateClient(endpoint, x => new FunctionsManagementClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new KmsManagementClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new NosqlClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new NotificationControlPlaneClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new ObjectStorageClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new QueueClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new VaultsClient(x, configuration)))
            .AddSingleton(_ => CreateClient(endpoint, x => new StreamAdminClient(x, configuration)));
    }

    private static T CreateClient<T>(string endpoint, Func<IBasicAuthenticationDetailsProvider, T> factory)
        where T : ClientBase
    {
        using var rsa = RSA.Create(2048);
        var client = factory(
            new SimpleAuthenticationDetailsProvider
            {
                TenantId = "tenant",
                UserId = "user",
                Fingerprint = "fingerprint",
                Region = Region.US_ASHBURN_1,
                PrivateKeySupplier = new PrivateKeySupplier(rsa.ExportRSAPrivateKeyPem()),
            }
        );
        client.SetEndpoint(endpoint);
        client.SetRealmSpecificEndpointTemplate(null);

        return client;
    }
}
