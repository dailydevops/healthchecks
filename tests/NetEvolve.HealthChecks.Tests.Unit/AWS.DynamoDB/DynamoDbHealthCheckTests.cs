namespace NetEvolve.HealthChecks.Tests.Unit.AWS.DynamoDB;

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.DynamoDB;
using TUnit.Mocks;

[TestGroup($"{nameof(AWS)}.{nameof(DynamoDB)}")]
public sealed class DynamoDbHealthCheckTests
{
    private const string TestName = $"{nameof(AWS)}.{nameof(DynamoDB)}";

    [Test]
    public async Task CheckHealthAsync_WhenContextNull_ThrowArgumentNullException()
    {
        // Arrange
        var optionsMonitor = IOptionsMonitor<DynamoDbOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new DynamoDbHealthCheck(serviceProvider, optionsMonitor);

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
        var optionsMonitor = IOptionsMonitor<DynamoDbOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new DynamoDbHealthCheck(serviceProvider, optionsMonitor);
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
        var optionsMonitor = IOptionsMonitor<DynamoDbOptions>.Mock();
        var serviceProvider = IServiceProvider.Mock();
        using var check = new DynamoDbHealthCheck(serviceProvider, optionsMonitor);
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
    [Arguments("ACTIVE", HealthStatus.Healthy, "Healthy")]
    [Arguments("UPDATING", HealthStatus.Healthy, "Healthy")]
    [Arguments("CREATING", HealthStatus.Unhealthy, "Unexpected table status: CREATING.")]
    [Arguments("DELETING", HealthStatus.Unhealthy, "Unexpected table status: DELETING.")]
    [Arguments(
        "INACCESSIBLE_ENCRYPTION_CREDENTIALS",
        HealthStatus.Unhealthy,
        "Unexpected table status: INACCESSIBLE_ENCRYPTION_CREDENTIALS."
    )]
    [Arguments("ARCHIVING", HealthStatus.Unhealthy, "Unexpected table status: ARCHIVING.")]
    [Arguments("ARCHIVED", HealthStatus.Unhealthy, "Unexpected table status: ARCHIVED.")]
    public async Task CheckHealthAsync_WhenTableHasStatus_ReportsWhetherTableIsUsable(
        string tableStatus,
        HealthStatus expectedStatus,
        string expectedDescription,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var client = new TableStatusClient(tableStatus);
        await using var provider = CreateProvider(client);

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(report.Entries[TestName].Status).IsEqualTo(expectedStatus);
            _ = await Assert.That(report.Entries[TestName].Description).IsEqualTo($"{TestName}: {expectedDescription}");
        }
    }

    private static ServiceProvider CreateProvider(AmazonDynamoDBClient client)
    {
        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddAWSDynamoDB(TestName, options =>
            {
                options.ServiceUrl = "http://localhost:4566";
                options.TableName = "test";
                options.Timeout = 10_000;
            });
        var provider = services.BuildServiceProvider();
        var clients =
            (ConcurrentDictionary<string, AmazonDynamoDBClient>)
                typeof(DynamoDbHealthCheck)
                    .GetField("_clients", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(provider.GetRequiredService<DynamoDbHealthCheck>())!;
        clients[TestName] = client;

        return provider;
    }

    private sealed class TableStatusClient(string tableStatus)
        : AmazonDynamoDBClient(new AnonymousAWSCredentials(), RegionEndpoint.EUCentral1)
    {
        public override Task<DescribeTableResponse> DescribeTableAsync(
            DescribeTableRequest request,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new DescribeTableResponse
                {
                    HttpStatusCode = HttpStatusCode.OK,
                    Table = new TableDescription { TableStatus = new TableStatus(tableStatus) },
                }
            );
    }
}
