namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System.Linq;
using System.Threading.Tasks;
using global::Azure.Data.Tables;
using global::Azure.Search.Documents;
using global::Azure.Security.KeyVault.Secrets;
using global::Azure.Storage.Queues;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NetEvolve.HealthChecks.Azure.KeyVault;
using NetEvolve.HealthChecks.Azure.Queues;
using NetEvolve.HealthChecks.Azure.Search;
using NetEvolve.HealthChecks.Azure.Tables;

public sealed class AzureKeyedServiceValidationTests
{
    private const string Key = "keyed-client";

    [Test]
    public async Task Validate_WhenOnlyKeyedClientIsRegistered_Succeeds()
    {
        // Arrange
        var services = new ServiceCollection();
        _ = services
            .AddKeyedSingleton<QueueServiceClient>(Key, new FakeQueueServiceClient())
            .AddKeyedSingleton<TableServiceClient>(Key, new FakeTableServiceClient())
            .AddKeyedSingleton<SearchClient>(Key, new FakeSearchClient())
            .AddKeyedSingleton<SecretClient>(Key, new FakeSecretClient());
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var rejected = ValidateAll(serviceProvider).Where(x => x.Result.Failed).Select(x => x.Options).ToArray();

        // Assert
        _ = await Assert.That(rejected).IsEmpty();
    }

    [Test]
    public async Task Validate_WhenKeyIsMissingAndUnkeyedClientIsRegistered_Fails()
    {
        // Arrange
        var services = new ServiceCollection();
        _ = services
            .AddSingleton<QueueServiceClient>(new FakeQueueServiceClient())
            .AddSingleton<TableServiceClient>(new FakeTableServiceClient())
            .AddSingleton<SearchClient>(new FakeSearchClient())
            .AddSingleton<SecretClient>(new FakeSecretClient());
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var accepted = ValidateAll(serviceProvider).Where(x => !x.Result.Failed).Select(x => x.Options).ToArray();

        // Assert
        _ = await Assert.That(accepted).IsEmpty();
    }

    private static (string Options, ValidateOptionsResult Result)[] ValidateAll(ServiceProvider serviceProvider)
    {
        var configuration = new ConfigurationBuilder().Build();

        return
        [
            (
                nameof(QueueClientAvailableOptions),
                new QueueClientAvailableConfigure(configuration, serviceProvider).Validate(
                    "test",
                    new QueueClientAvailableOptions
                    {
                        QueueName = "test",
                        Mode = QueueClientCreationMode.ServiceProvider,
                        KeyedService = Key,
                    }
                )
            ),
            (
                nameof(QueueServiceAvailableOptions),
                new QueueServiceAvailableConfigure(configuration, serviceProvider).Validate(
                    "test",
                    new QueueServiceAvailableOptions
                    {
                        Mode = QueueClientCreationMode.ServiceProvider,
                        KeyedService = Key,
                    }
                )
            ),
            (
                nameof(TableClientAvailableOptions),
                new TableClientAvailableConfigure(configuration, serviceProvider).Validate(
                    "test",
                    new TableClientAvailableOptions
                    {
                        TableName = "test",
                        Mode = TableClientCreationMode.ServiceProvider,
                        KeyedService = Key,
                    }
                )
            ),
            (
                nameof(TableServiceAvailableOptions),
                new TableServiceAvailableConfigure(configuration, serviceProvider).Validate(
                    "test",
                    new TableServiceAvailableOptions
                    {
                        Mode = TableClientCreationMode.ServiceProvider,
                        KeyedService = Key,
                    }
                )
            ),
            (
                nameof(SearchAvailableOptions),
                new SearchAvailableConfigure(configuration, serviceProvider).Validate(
                    "test",
                    new SearchAvailableOptions
                    {
                        IndexName = "test",
                        Mode = ClientCreationMode.ServiceProvider,
                        KeyedService = Key,
                    }
                )
            ),
            (
                nameof(KeyVaultSecretAvailableOptions),
                new KeyVaultSecretAvailableConfigure(configuration, serviceProvider).Validate(
                    "test",
                    new KeyVaultSecretAvailableOptions
                    {
                        Mode = KeyVaultClientCreationMode.ServiceProvider,
                        KeyedService = Key,
                    }
                )
            ),
        ];
    }

    private sealed class FakeQueueServiceClient : QueueServiceClient;

    private sealed class FakeTableServiceClient : TableServiceClient;

    private sealed class FakeSearchClient : SearchClient;

    private sealed class FakeSecretClient : SecretClient;
}
