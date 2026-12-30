namespace NetEvolve.HealthChecks.Tests.Unit.AWS.EC2;

using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.EC2;
using Amazon.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.EC2;
using TUnit.Mocks;

[TestGroup($"{nameof(AWS)}.{nameof(EC2)}")]
public sealed class ElasticComputeCloudHealthCheckTests
{
    private const string TestName = $"{nameof(AWS)}.{nameof(EC2)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<ElasticComputeCloudOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new ElasticComputeCloudHealthCheck(serviceProvider, optionsMonitor);

        // Act
        async Task Act() => _ = await check.CheckHealthAsync(null!, default);

        // Assert
        _ = await Assert.ThrowsAsync<ArgumentNullException>("context", Act);
    }

    [Test]
    public async Task CheckHealthAsync_WhenCancellationTokenIsCancelled_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<ElasticComputeCloudOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new ElasticComputeCloudHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };
        var cancelledToken = new CancellationToken(true);

        // Act
        var result = await check.CheckHealthAsync(context, cancelledToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Cancellation requested.");
        }
    }

    [Test]
    public async Task CheckHealthAsync_WhenOptionsAreNull_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var optionsMonitor = IOptionsMonitor<ElasticComputeCloudOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new ElasticComputeCloudHealthCheck(serviceProvider, optionsMonitor);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(TestName, check, null, null),
        };

        // Act
        var result = await check.CheckHealthAsync(context, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(result.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(result.Description).IsEqualTo($"{TestName}: Missing configuration.");
        }
    }

    [Test]
    [NotInParallel]
    [Arguments(null, null, "eu-central-1", null)]
    [Arguments("", null, "eu-central-1", null)]
    [Arguments(null, "us-west-2", "us-west-2", null)]
    [Arguments("http://localhost:4566", null, null, "http://localhost:4566")]
    public async Task GetClient_WhenDefaultRegionExists_UsesItOnlyWithoutServiceUrlAndRegionEndpoint(
        string? endpoint,
        string? region,
        string? expectedRegion,
        string? expectedEndpoint
    )
    {
        // Arrange
        const string regionVariable = "AWS_REGION";
        await using var provider = new ServiceCollection()
            .AddOptions()
            .AddSingleton<ElasticComputeCloudHealthCheck>()
            .BuildServiceProvider();
        var getClient = typeof(ElasticComputeCloudHealthCheck)
            .GetMethod("GetClient", BindingFlags.Instance | BindingFlags.NonPublic)!
            .CreateDelegate<Func<string, ElasticComputeCloudOptions, AmazonEC2Client>>(
                provider.GetRequiredService<ElasticComputeCloudHealthCheck>()
            );
        var options = new ElasticComputeCloudOptions
        {
            KeyName = "test",
            Mode = CreationMode.BasicAuthentication,
            AccessKey = "test",
            SecretKey = "test",
            ServiceUrl = endpoint,
            RegionEndpoint = region is null ? null : RegionEndpoint.GetBySystemName(region),
        };
        var previousRegion = Environment.GetEnvironmentVariable(regionVariable);

        try
        {
            Environment.SetEnvironmentVariable(regionVariable, "eu-central-1");
            FallbackRegionFactory.Reset();

            // Act
            var config = getClient(TestName, options).Config;

            // Assert
            using (Assert.Multiple())
            {
                _ = await Assert.That(config.RegionEndpoint?.SystemName).IsEqualTo(expectedRegion);
                _ = await Assert.That(config.ServiceURL?.TrimEnd('/')).IsEqualTo(expectedEndpoint);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(regionVariable, previousRegion);
            FallbackRegionFactory.Reset();
        }
    }
}
