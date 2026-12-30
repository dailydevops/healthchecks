namespace NetEvolve.HealthChecks.Tests.Integration.Apache.RocketMQ;

using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Apache.RocketMQ;
using Org.Apache.Rocketmq;

[ClassDataSource<RocketMQContainer>(Shared = SharedType.PerClass)]
[InheritsTests]
[TestGroup($"{nameof(Apache)}.{nameof(RocketMQ)}")]
[TestGroup("Z00TestGroup")]
public sealed class RocketMQHealthCheckTests : RocketMQHealthCheckBaseTests
{
    private readonly RocketMQContainer _accessor;

    public RocketMQHealthCheckTests(RocketMQContainer accessor)
        : base(accessor) => _accessor = accessor;

    [Test]
    public async Task CheckHealthAsync_WhenProbedTwice_ShouldReuseProducer(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddRocketMQ("test", options =>
            {
                options.Endpoint = _accessor.Endpoint;
                options.Topic = _accessor.Topic;
                options.AccessKey = _accessor.AccessKey;
                options.AccessSecret = _accessor.AccessSecret;
                options.Timeout = 30000;
            });
        await using var serviceProvider = services.BuildServiceProvider();
        var healthChecks = serviceProvider.GetRequiredService<HealthCheckService>();

        // There is no public seam to observe the cached producer.
        var check = serviceProvider.GetRequiredService<RocketMQHealthCheck>();
        var producers =
            (ConcurrentDictionary<string, Task<Producer>>)
                typeof(RocketMQHealthCheck)
                    .GetField("_producers", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .GetValue(check)!;

        // Act
        var first = await healthChecks.CheckHealthAsync(cancellationToken);
        var producer = producers["test"];
        var second = await healthChecks.CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(first.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(second.Status).IsEqualTo(HealthStatus.Healthy);
            _ = await Assert.That(ReferenceEquals(producers["test"], producer)).IsTrue();
        }
    }
}
