namespace NetEvolve.HealthChecks.Tests.Unit.AWS;

using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.AWS.CloudWatch;
using NetEvolve.HealthChecks.AWS.DynamoDB;
using NetEvolve.HealthChecks.AWS.EC2;
using NetEvolve.HealthChecks.AWS.Kinesis;
using NetEvolve.HealthChecks.AWS.KMS;
using NetEvolve.HealthChecks.AWS.S3;
using NetEvolve.HealthChecks.AWS.SecretsManager;
using NetEvolve.HealthChecks.AWS.SNS;
using NetEvolve.HealthChecks.AWS.SQS;
using NetEvolve.HealthChecks.AWS.SystemsManager;

[TestGroup(nameof(AWS))]
public sealed class ClientReuseTests
{
    [Test]
    [Arguments(typeof(CloudWatchHealthCheck), typeof(CloudWatchOptions))]
    [Arguments(typeof(DynamoDbHealthCheck), typeof(DynamoDbOptions))]
    [Arguments(typeof(ElasticComputeCloudHealthCheck), typeof(ElasticComputeCloudOptions))]
    [Arguments(typeof(KeyManagementServiceHealthCheck), typeof(KeyManagementServiceOptions))]
    [Arguments(typeof(KinesisHealthCheck), typeof(KinesisOptions))]
    [Arguments(typeof(SecretsManagerHealthCheck), typeof(SecretsManagerOptions))]
    [Arguments(typeof(SimpleNotificationServiceHealthCheck), typeof(SimpleNotificationServiceOptions))]
    [Arguments(typeof(SimpleQueueServiceHealthCheck), typeof(SimpleQueueServiceOptions))]
    [Arguments(typeof(SimpleStorageServiceHealthCheck), typeof(SimpleStorageServiceOptions))]
    [Arguments(typeof(SystemsManagerHealthCheck), typeof(SystemsManagerOptions))]
    public async Task GetClient_WhenCalledTwice_ReusesClientUntilDisposed(Type healthCheckType, Type optionsType)
    {
        ArgumentNullException.ThrowIfNull(healthCheckType);
        ArgumentNullException.ThrowIfNull(optionsType);

        // Arrange
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        await using var serviceProvider = new ServiceCollection()
            .AddOptions()
            .AddSingleton(healthCheckType)
            .BuildServiceProvider();
        var healthCheck = serviceProvider.GetRequiredService(healthCheckType);
        var getClient = healthCheckType.GetMethod("GetClient", flags)!;
        var clients = (ICollection)healthCheckType.GetField("_clients", flags)!.GetValue(healthCheck)!;
        var options = Activator.CreateInstance(optionsType)!;
        optionsType.GetProperty("AccessKey")!.SetValue(options, "test");
        optionsType.GetProperty("SecretKey")!.SetValue(options, "test");
        optionsType.GetProperty("ServiceUrl")!.SetValue(options, "http://localhost:4566");
        var modeProperty = optionsType.GetProperty("Mode")!;
        modeProperty.SetValue(options, Enum.ToObject(Nullable.GetUnderlyingType(modeProperty.PropertyType)!, 0));

        // Act
        var first = getClient.Invoke(healthCheck, ["Test", options]);
        var second = getClient.Invoke(healthCheck, ["test", options]);
        var other = getClient.Invoke(healthCheck, ["Other", options]);
        var countBeforeDispose = clients.Count;
        ((IDisposable)healthCheck).Dispose();

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(ReferenceEquals(first, second)).IsTrue();
            _ = await Assert.That(ReferenceEquals(first, other)).IsFalse();
            _ = await Assert.That(countBeforeDispose).IsEqualTo(2);
            _ = await Assert.That(clients.Count).IsEqualTo(0);
        }
    }
}
