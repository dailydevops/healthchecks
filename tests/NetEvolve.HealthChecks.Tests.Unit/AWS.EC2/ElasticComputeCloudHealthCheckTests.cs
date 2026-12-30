namespace NetEvolve.HealthChecks.Tests.Unit.AWS.EC2;

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.EC2;
using Amazon.EC2.Model;
using Amazon.Runtime;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.EC2;
using NetEvolve.HealthChecks.Tests.Unit.Internals;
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

    [Test]
    [Arguments(null, "No key pair with name 'test' found.")]
    [Arguments(0, "No key pair with name 'test' found.")]
    [Arguments(1, "Healthy")]
    public async Task CheckHealthAsync_WhenResponseHasKeyPairCount_ReportsWhetherKeyPairExists(
        int? keyPairCount,
        string expected,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new KeyPairClient(keyPairCount);
        await using var provider = CreateProvider(client);

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        _ = await Assert.That(report.Entries[TestName].Description).IsEqualTo($"{TestName}: {expected}");
    }

    private static ServiceProvider CreateProvider(AmazonEC2Client client)
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddAWSEC2(TestName, options =>
            {
                options.ServiceUrl = "http://localhost:4566";
                options.KeyName = "test";
                options.Timeout = 10_000;
            });
        var provider = services.BuildServiceProvider();
        var clients =
            (ConcurrentDictionary<string, AmazonEC2Client>)
                typeof(ElasticComputeCloudHealthCheck)
                    .GetField("_clients", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(provider.GetRequiredService<ElasticComputeCloudHealthCheck>())!;
        clients[TestName] = client;

        return provider;
    }

    /// <summary>
    /// Leaves <see cref="DescribeKeyPairsResponse.KeyPairs"/> <see langword="null"/> without a count,
    /// as the SDK does for an empty response.
    /// </summary>
    private sealed class KeyPairClient(int? keyPairCount)
        : AmazonEC2Client(new AnonymousAWSCredentials(), RegionEndpoint.EUCentral1)
    {
        public override Task<DescribeKeyPairsResponse> DescribeKeyPairsAsync(
            DescribeKeyPairsRequest request,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new DescribeKeyPairsResponse
                {
                    HttpStatusCode = HttpStatusCode.OK,
                    KeyPairs = keyPairCount is null
                        ? null
                        : [.. Enumerable.Repeat(new KeyPairInfo { KeyName = "test" }, keyPairCount.Value)],
                }
            );
    }

    [Test]
    public async Task CheckHealthAsync_WhenKeyPairIsNotFound_ShouldReturnUnhealthy(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        // The client repeats refused connections for several seconds, but not a rejected request.
        await using var server = await LocalHttpServer.StartAsync(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return context.Response.WriteAsync(
                    "<Response><Errors><Error><Code>InvalidKeyPair.NotFound</Code></Error></Errors></Response>",
                    context.RequestAborted
                );
            },
            cancellationToken
        );

        // Act
        var entry = await HealthCheckRunner.RunAsync(healthChecks => healthChecks.AddAWSEC2("Test", options =>
                {
                    options.Mode = CreationMode.BasicAuthentication;
                    options.AccessKey = "test";
                    options.SecretKey = "test";
                    options.ServiceUrl = server.GetAddress();
                    options.KeyName = "missing";
                    options.Timeout = 10_000;
                }), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert
                .That((entry.Exception as AmazonEC2Exception)?.ErrorCode)
                .IsEqualTo("InvalidKeyPair.NotFound");
        }
    }
}
