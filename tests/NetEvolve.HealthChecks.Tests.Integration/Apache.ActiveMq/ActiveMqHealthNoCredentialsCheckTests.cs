namespace NetEvolve.HealthChecks.Tests.Integration.Apache.ActiveMq;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Apache.ActiveMq;

[ClassDataSource<ActiveMqNoCredentials>(Shared = SharedType.PerClass)]
[InheritsTests]
[TestGroup($"{nameof(Apache)}.{nameof(ActiveMq)}")]
[TestGroup("Z00TestGroup")]
public sealed class ActiveMqHealthNoCredentialsCheckTests : ActiveMqHealthCheckBaseTests
{
    private readonly ActiveMqNoCredentials _accessor;

    public ActiveMqHealthNoCredentialsCheckTests(ActiveMqNoCredentials accessor)
        : base(accessor) => _accessor = accessor;

    [Test]
    public async Task AddActiveMq_WhenBrokerAnswersAfterTimeout_Degraded(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var forwarding = ForwardWithDelayAsync();

        await RunAndVerify(healthChecks => healthChecks.AddActiveMq("TestContainerDegraded", options =>
                {
                    options.BrokerAddress = $"tcp://{listener.LocalEndpoint}";
                    options.Timeout = 100;
                }), HealthStatus.Degraded, cancellationToken: cancellationToken);

        await forwarding;

        async Task ForwardWithDelayAsync()
        {
            using var client = await listener.AcceptTcpClientAsync(cancellationToken);
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);

            var brokerAddress = new Uri(_accessor.BrokerAddress);
            using var broker = new TcpClient();
            await broker.ConnectAsync(brokerAddress.Host, brokerAddress.Port, cancellationToken);

            var clientStream = client.GetStream();
            var brokerStream = broker.GetStream();

            // The client closes the connection at the end of the probe, which ends one of the directions.
            _ = await Task.WhenAny(
                clientStream.CopyToAsync(brokerStream, cancellationToken),
                brokerStream.CopyToAsync(clientStream, cancellationToken)
            );
        }
    }
}
