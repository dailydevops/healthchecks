namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using global::Minio;
using Confluent.Kafka;
using global::Azure.Storage.Queues;
using global::Grpc.Core;
using global::Milvus.Client;
using Google.Cloud.Firestore;
using Google.Cloud.SecretManager.V1;
using Google.Cloud.Storage.V1;
using KurrentDB.Client;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.HealthChecks.Apache.Kafka;
using NetEvolve.HealthChecks.AWS.S3;
using NetEvolve.HealthChecks.AWS.SQS;
using NetEvolve.HealthChecks.Azure.Queues;
using NetEvolve.HealthChecks.Consul;
using NetEvolve.HealthChecks.GCP.Firestore;
using NetEvolve.HealthChecks.GCP.SecretManager;
using NetEvolve.HealthChecks.GCP.Storage;
using NetEvolve.HealthChecks.Http;
using NetEvolve.HealthChecks.KurrentDb;
using NetEvolve.HealthChecks.Milvus;
using NetEvolve.HealthChecks.Minio;
using NetEvolve.HealthChecks.Redpanda;
using NetEvolve.HealthChecks.Smtp;
using ConsulClient = global::Consul.ConsulClient;
using IConsulClient = global::Consul.IConsulClient;

public sealed class UnresponsiveServerTests
{
    private static readonly Dictionary<string, Action<IHealthChecksBuilder, Uri, Uri>> _packages = new(
        StringComparer.Ordinal
    )
    {
        ["Http"] = static (builder, server, grpcServer) =>
            builder.AddHttp("Test", options => options.Uri = server.AbsoluteUri),
        ["Smtp"] = static (builder, server, grpcServer) => builder.AddSmtp("Test", options =>
            {
                options.Host = server.Host;
                options.Port = server.Port;
            }),
        ["Consul"] = static (builder, server, grpcServer) =>
        {
            _ = builder.Services.AddSingleton<IConsulClient>(_ => new ConsulClient(config => config.Address = server));
            _ = builder.AddConsul("Test");
        },
        ["KurrentDb"] = static (builder, tcpServer, server) =>
        {
            _ = builder.Services.AddSingleton(_ => new KurrentDBClient(
                KurrentDBClientSettings.Create($"kurrentdb://{server.Authority}?tls=false")
            ));
            _ = builder.AddKurrentDb("Test");
        },
        ["Milvus"] = static (builder, tcpServer, server) =>
        {
            _ = builder.Services.AddSingleton(_ => new MilvusClient(server.Host, server.Port));
            _ = builder.AddMilvus("Test");
        },
        ["Minio"] = static (builder, server, grpcServer) =>
        {
            _ = builder.Services.AddSingleton<IMinioClient>(_ =>
                new MinioClient().WithEndpoint(server).WithCredentials("test", "test").Build()
            );
            _ = builder.AddMinio("Test", options => options.BucketName = "test");
        },
        ["Kafka"] = static (builder, server, grpcServer) => builder.AddKafka("Test", options =>
            {
                options.Configuration = new ProducerConfig { BootstrapServers = server.Authority };
                options.Mode = NetEvolve.HealthChecks.Apache.Kafka.ProducerHandleMode.Create;
                options.Topic = "test";
            }),
        ["Redpanda"] = static (builder, server, grpcServer) => builder.AddRedpanda("Test", options =>
            {
                options.Configuration = new ProducerConfig { BootstrapServers = server.Authority };
                options.Mode = NetEvolve.HealthChecks.Redpanda.ProducerHandleMode.Create;
                options.Topic = "test";
            }),
        ["Firestore"] = static (builder, tcpServer, server) =>
        {
            _ = builder.Services.AddSingleton(_ =>
                new FirestoreDbBuilder
                {
                    ProjectId = "test",
                    Endpoint = server.Authority,
                    ChannelCredentials = ChannelCredentials.Insecure,
                }.Build()
            );
            _ = builder.AddFirestore("Test");
        },
        ["SecretManager"] = static (builder, tcpServer, server) =>
        {
            _ = builder.Services.AddSingleton(_ =>
                new SecretManagerServiceClientBuilder
                {
                    Endpoint = server.Authority,
                    ChannelCredentials = ChannelCredentials.Insecure,
                }.Build()
            );
            _ = builder.AddSecretManager("Test", options =>
            {
                options.ProjectId = "test";
                options.SecretId = "test";
            });
        },
        ["CloudStorage"] = static (builder, server, grpcServer) =>
        {
            _ = builder.Services.AddSingleton(_ =>
                new StorageClientBuilder { BaseUri = $"{server}storage/v1/", UnauthenticatedAccess = true }.Build()
            );
            _ = builder.AddCloudStorage("Test", options => options.BucketName = "test");
        },
        ["S3"] = static (builder, server, grpcServer) => builder.AddAWSS3("Test", options =>
            {
                options.ServiceUrl = server.AbsoluteUri;
                options.BucketName = "test";
                options.Mode = NetEvolve.HealthChecks.AWS.S3.CreationMode.BasicAuthentication;
                options.AccessKey = "test";
                options.SecretKey = "test";
            }),
        ["SQS"] = static (builder, server, grpcServer) => builder.AddAWSSQS("Test", options =>
            {
                options.ServiceUrl = server.AbsoluteUri;
                options.QueueName = "test";
                options.Mode = NetEvolve.HealthChecks.AWS.SQS.CreationMode.BasicAuthentication;
                options.AccessKey = "test";
                options.SecretKey = "test";
            }),
        ["AzureQueues"] = static (builder, server, grpcServer) =>
        {
            _ = builder.Services.AddSingleton(_ => new QueueServiceClient(server));
            _ = builder.AddQueueClientAvailability("Test", options =>
            {
                options.Mode = QueueClientCreationMode.ServiceProvider;
                options.QueueName = "test";
            });
        },
    };

    public static IEnumerable<string> GetPackages() => _packages.Keys;

    [Test]
    [MethodDataSource(nameof(GetPackages))]
    public async Task CheckHealthAsync_WhenServerNeverAnswers_ShouldEndAtTheLimit(
        string package,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // The operating system accepts the connection, but nobody ever answers the request.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = new Uri($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}");

        // This server speaks HTTP/2, so the keepalive of the gRPC clients succeeds although no call is ever answered.
        await using var grpcServer = await LocalHttpServer.StartAsync(
            WithholdResponseAsync,
            cancellationToken,
            HttpProtocols.Http2
        );

        var services = new ServiceCollection();
        _ = services.AddLogging().AddHttpClient().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _packages[package](services.AddHealthChecks(), server, new Uri(grpcServer.GetAddress()));
        await using var provider = services.BuildServiceProvider();

        var registrations = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;
        var registration = await Assert.That(registrations).HasSingleItem();
        var check = registration!.Factory(provider);
        var timeProvider = new ShortLimitTimeProvider();
        check
            .GetType()
            .GetProperty(nameof(TimeProvider), BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(check, timeProvider);

        // Act
        var result = await check
            .CheckHealthAsync(new HealthCheckContext { Registration = registration }, cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(timeProvider.Limit).IsEqualTo(TimeSpan.FromSeconds(30));
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo("Test: No response within the limit of 30000 ms.");
        }
    }

    private static async Task WithholdResponseAsync(HttpContext context)
    {
        // KurrentDB limits the discovery of the server features, but not the calls after it.
        if (context.Request.Path.Value!.Contains("ServerFeatures", StringComparison.Ordinal))
        {
            context.Response.ContentType = "application/grpc";
            context.Response.Headers["grpc-status"] = $"{(int)StatusCode.Unimplemented}";
            return;
        }

        await Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted);
    }
}
