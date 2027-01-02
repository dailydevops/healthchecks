namespace NetEvolve.HealthChecks.Tests.Integration.Apache.RocketMQ;

using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Docker.DotNet;
using Docker.DotNet.Models;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using global::Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Org.Apache.Rocketmq;

/// <summary>
/// Provides a Testcontainers-based RocketMQ broker for integration testing.
/// Uses the Apache RocketMQ docker image to spin up a name server, a broker and a proxy.
/// </summary>
/// <remarks>
/// The .NET client is a gRPC client, which talks to the RocketMQ proxy (not the name server), so the
/// proxy container's gRPC port is exposed as the health check <see cref="Endpoint"/>.
/// </remarks>
public sealed class RocketMQContainer : IAsyncInitializer, IAsyncDisposable, IRocketMQAccessor
{
    private const string ImageName = "apache/rocketmq:5.3.1";
    private const string NameServerAlias = "namesrv";
    private const string BrokerAlias = "broker";
    private const string ProxyAlias = "proxy";
    private const int NameServerPort = 9876;
    private const int BrokerPort = 10911;
    private const string ClusterName = "DefaultCluster";
    private const string TopicName = "health-check-topic";
    private const string ProxyConfigPath = "/home/rocketmq/rocketmq-5.3.1/conf/rmq-proxy.json";

    // Disposing a producer notifies the proxy in the background, without any way to wait for it. If the
    // proxy stops meanwhile, the client throws on a thread pool thread and ends the test process.
    private static readonly TimeSpan ClientTerminationDelay = TimeSpan.FromSeconds(5);

    private readonly INetwork _network = new NetworkBuilder().Build();

    private readonly IContainer _nameServer;
    private readonly IContainer _broker;

    private int _proxyGrpcPort;
    private IContainer _proxy;

    public RocketMQContainer()
    {
        _nameServer = new ContainerBuilder(ImageName)
            .WithNetwork(_network)
            .WithNetworkAliases(NameServerAlias)
            .WithCommand("sh", "mqnamesrv")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(NameServerPort))
            .WithLogger(NullLogger.Instance)
            .Build();

        _broker = new ContainerBuilder(ImageName)
            .WithNetwork(_network)
            .WithNetworkAliases(BrokerAlias)
            .WithEnvironment("NAMESRV_ADDR", $"{NameServerAlias}:{NameServerPort}")
            .WithCommand("sh", "mqbroker")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(BrokerPort))
            .WithLogger(NullLogger.Instance)
            .Build();

        _proxyGrpcPort = GetFreePort();
        _proxy = BuildProxyContainer(_proxyGrpcPort);
    }

    // The proxy always reports its own configured `grpcServerPort` (not the Docker-mapped host
    // port) as the address for clients to (re)connect to when handling route/send RPCs. Docker
    // assigns a random host port for the gRPC binding, which never matches that hardcoded value,
    // so every call beyond the first would be misdirected. Pinning `grpcServerPort` to the same
    // free port used for the host<->container port mapping keeps both sides in sync.
    private IContainer BuildProxyContainer(int grpcPort)
    {
        var proxyConfig = $$"""
            {
              "rocketMQClusterName": "{{ClusterName}}",
              "proxyMode": "CLUSTER",
              "grpcServerPort": {{grpcPort}}
            }
            """;

        return new ContainerBuilder(ImageName)
            .WithNetwork(_network)
            .WithNetworkAliases(ProxyAlias)
            .WithEnvironment("NAMESRV_ADDR", $"{NameServerAlias}:{NameServerPort}")
            .WithPortBinding(grpcPort, grpcPort)
            .WithResourceMapping(Encoding.UTF8.GetBytes(proxyConfig), FilePath.Of(ProxyConfigPath))
            .WithCommand("sh", "mqproxy")
            // The proxy resolves the broker's route info from the name server on its own client-side
            // cache, which only refreshes on a fixed interval. Starting the proxy can therefore race
            // the broker's registration and crash on its first attempt (fails to create its internal
            // system topics); let Docker restart it rather than failing the test.
            .WithCreateParameterModifier(parameters =>
            {
                parameters.HostConfig ??= new HostConfig();
                parameters.HostConfig.RestartPolicy = new RestartPolicy
                {
                    Name = RestartPolicyKind.OnFailure,
                    MaximumRetryCount = 10,
                };
            })
            // Docker accepts connections on the mapped port long before the proxy itself listens, so an
            // open port is no proof of readiness. The proxy logs this message after its gRPC server started.
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilMessageIsLogged("rocketmq-proxy startup successfully", strategy =>
                        strategy.WithRetries(60).WithInterval(TimeSpan.FromSeconds(2))
                    )
            )
            .WithLogger(NullLogger.Instance)
            .Build();
    }

    public string Endpoint => $"{_proxy.Hostname}:{_proxyGrpcPort}";

    public string Topic => TopicName;

    public string? AccessKey => null;

    public string? AccessSecret => null;

    public async Task InitializeAsync()
    {
        await _network.CreateAsync().ConfigureAwait(false);
        await _nameServer.StartAsync().ConfigureAwait(false);
        await _broker.StartAsync().ConfigureAwait(false);

        // The gRPC proxy resolves a topic's route from the name server before forwarding a
        // publish request; it does not trigger the broker's auto-create-topic behavior the way
        // publishing directly through the native remoting protocol would. Without this, every
        // send fails with "No topic route info in name server for the topic".
        //
        // The broker registers itself with the name server asynchronously after startup, so the
        // first few attempts can race that registration; mqadmin still exits 0 in that case and
        // only reports the failure in stdout, so both must be checked.
        const int maxAttempts = 20;
        var topicCreated = false;

        for (var attempt = 1; attempt <= maxAttempts && !topicCreated; attempt++)
        {
            var updateTopicResult = await _broker
                .ExecAsync([
                    "sh",
                    "mqadmin",
                    "updateTopic",
                    "-n",
                    $"{NameServerAlias}:{NameServerPort}",
                    "-c",
                    ClusterName,
                    "-t",
                    TopicName,
                ])
                .ConfigureAwait(false);

            topicCreated =
                updateTopicResult.ExitCode == 0
                && !updateTopicResult.Stdout.Contains("[error]", StringComparison.Ordinal);

            if (!topicCreated)
            {
                if (attempt == maxAttempts)
                {
                    throw new InvalidOperationException(
                        $"Failed to create RocketMQ topic '{TopicName}'. Stdout: {updateTopicResult.Stdout} Stderr: {updateTopicResult.Stderr}"
                    );
                }

                await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
        }

        // GetFreePort() only reserves a port at the moment it's called; another process can still
        // claim it before Docker binds the container to it. Rebuild the proxy with a freshly chosen
        // port and retry rather than failing the test outright on that rare race.
        const int maxPortAttempts = 5;
        var proxyStarted = false;

        for (var attempt = 1; attempt <= maxPortAttempts && !proxyStarted; attempt++)
        {
            try
            {
                await _proxy.StartAsync().ConfigureAwait(false);
                proxyStarted = true;
            }
            catch (DockerApiException) when (attempt < maxPortAttempts)
            {
                await _proxy.DisposeAsync().ConfigureAwait(false);
                _proxyGrpcPort = GetFreePort();
                _proxy = BuildProxyContainer(_proxyGrpcPort);
            }
        }

        // The first requests to a freshly started proxy can exceed the request timeout of the client, which
        // does not retry. Connect once like the health check does, before any test relies on it.
        const int maxWarmUpAttempts = 20;
        var clientConfig = new ClientConfig.Builder().SetEndpoints(Endpoint).Build();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var producer = await new Producer.Builder()
                    .SetClientConfig(clientConfig)
                    .SetTopics(TopicName)
                    .Build()
                    .ConfigureAwait(false);
                await producer.DisposeAsync().ConfigureAwait(false);
                return;
            }
            catch (RpcException) when (attempt < maxWarmUpAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
        }
    }

    private static int GetFreePort()
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)socket.LocalEndPoint!).Port;
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Delay(ClientTerminationDelay).ConfigureAwait(false);
        await _proxy.DisposeAsync().ConfigureAwait(false);
        await _broker.DisposeAsync().ConfigureAwait(false);
        await _nameServer.DisposeAsync().ConfigureAwait(false);
        await _network.DisposeAsync().ConfigureAwait(false);
    }
}
