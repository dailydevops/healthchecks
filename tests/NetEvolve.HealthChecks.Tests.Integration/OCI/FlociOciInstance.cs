namespace NetEvolve.HealthChecks.Tests.Integration.OCI;

using System;
using System.Threading;
using System.Threading.Tasks;
using Floci.Testcontainers.Oci;
using Microsoft.Extensions.Logging.Abstractions;
using Oci.Common;
using Oci.Common.Auth;
using Oci.CoreService;
using Oci.CoreService.Models;
using Oci.FunctionsService;
using Oci.FunctionsService.Models;
using Oci.KeymanagementService;
using Oci.KeymanagementService.Models;
using Oci.NosqlService;
using Oci.NosqlService.Models;
using Oci.ObjectstorageService;
using Oci.ObjectstorageService.Models;
using Oci.OnsService;
using Oci.OnsService.Models;
using Oci.QueueService;
using Oci.QueueService.Models;
using Oci.StreamingService;
using Oci.StreamingService.Models;
using Oci.VaultService;
using Oci.VaultService.Models;
using TUnit.Core.Interfaces;

public sealed class FlociOciInstance : IAsyncInitializer, IAsyncDisposable
{
    internal const string BucketName = "test-bucket";
    internal const string TableName = "test_table";

    private readonly FlociOciContainer _container = new FlociOciBuilder(
        /*dockerimage*/"floci/floci-oci:0.10.0"
    )
        .WithoutDockerSocket()
        .WithEnvironment("FLOCI_OCI_SERVICES_STREAMING_MOCK", "true")
        // Without the mock the service needs a registry container, which the Docker socket would have to start.
        .WithEnvironment("FLOCI_OCI_SERVICES_ARTIFACTS_MOCK", "true")
        .WithLogger(NullLogger.Instance)
        .Build();

    public string CompartmentId => _container.TenancyId;

    public string NamespaceName => _container.Namespace;

    public string SecretId { get; private set; } = default!;

    public string KeyId { get; private set; } = default!;

    public string DisabledKeyId { get; private set; } = default!;

    public string QueueId { get; private set; } = default!;

    public string FunctionId { get; private set; } = default!;

    public string StreamId { get; private set; } = default!;

    public string TopicId { get; private set; } = default!;

    public string RepositoryId { get; private set; } = default!;

    public T CreateClient<T>(Func<IBasicAuthenticationDetailsProvider, T> factory)
        where T : ClientBase
    {
        ArgumentNullException.ThrowIfNull(factory);

        var client = factory(
            new SimpleAuthenticationDetailsProvider
            {
                TenantId = _container.TenancyId,
                UserId = _container.UserId,
                Fingerprint = _container.Fingerprint,
                Region = Region.FromRegionId(_container.Region),
                PrivateKeySupplier = new PrivateKeySupplier(_container.GetPrivateKeyPem()),
            }
        );
        client.SetEndpoint(_container.GetEndpoint());

        // Otherwise some clients keep calling the real endpoint of the region.
        client.SetRealmSpecificEndpointTemplate(null);

        return client;
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        // Some resources need a moment until they are active.
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await Task.WhenAll(
                CreateBucketAsync(timeout.Token),
                CreateKeysAndSecretAsync(timeout.Token),
                CreateQueueAsync(timeout.Token),
                CreateFunctionAsync(timeout.Token),
                CreateTableAsync(timeout.Token),
                CreateStreamAsync(timeout.Token),
                CreateTopicAsync(timeout.Token),
                CreateContainerRepositoryAsync(timeout.Token)
            )
            .ConfigureAwait(false);
    }

    private async Task CreateBucketAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = CreateClient(x => new ObjectStorageClient(x));
        var details = new CreateBucketDetails { Name = BucketName, CompartmentId = CompartmentId };
        _ = await client
            .CreateBucket(
                new() { NamespaceName = NamespaceName, CreateBucketDetails = details },
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateKeysAndSecretAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var vaults = CreateClient(x => new KmsVaultClient(x));
        var vaultDetails = new CreateVaultDetails
        {
            CompartmentId = CompartmentId,
            DisplayName = "test-vault",
            VaultType = CreateVaultDetails.VaultTypeEnum.Default,
        };
        var vault = await vaults
            .CreateVault(new() { CreateVaultDetails = vaultDetails }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        using var keys = CreateClient(x => new KmsManagementClient(x));
        var keyDetails = new CreateKeyDetails
        {
            CompartmentId = CompartmentId,
            DisplayName = "test-key",
            KeyShape = new() { Algorithm = KeyShape.AlgorithmEnum.Aes, Length = 32 },
        };
        var key = await keys.CreateKey(new() { CreateKeyDetails = keyDetails }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        KeyId = key.Key.Id;

        var disabledKey = await keys.CreateKey(
                new() { CreateKeyDetails = keyDetails },
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        DisabledKeyId = disabledKey.Key.Id;
        _ = await keys.DisableKey(new() { KeyId = DisabledKeyId }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        using var secrets = CreateClient(x => new VaultsClient(x));
        var secretDetails = new CreateSecretDetails
        {
            CompartmentId = CompartmentId,
            VaultId = vault.Vault.Id,
            KeyId = KeyId,
            SecretName = "test-secret",
            SecretContent = new Base64SecretContentDetails { Content = "dGVzdA==" },
        };
        var secret = await secrets
            .CreateSecret(new() { CreateSecretDetails = secretDetails }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        SecretId = secret.Secret.Id;
        await WaitForAsync(
                async () =>
                    (
                        await secrets
                            .GetSecret(new() { SecretId = SecretId }, cancellationToken: cancellationToken)
                            .ConfigureAwait(false)
                    )
                        .Secret
                        .LifecycleState == Secret.LifecycleStateEnum.Active,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateQueueAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = CreateClient(x => new QueueAdminClient(x));
        var details = new CreateQueueDetails { CompartmentId = CompartmentId, DisplayName = "test-queue" };
        _ = await client
            .CreateQueue(new() { CreateQueueDetails = details }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        await WaitForAsync(
                async () =>
                {
                    var queues = await client
                        .ListQueues(new() { CompartmentId = CompartmentId }, cancellationToken: cancellationToken)
                        .ConfigureAwait(false);
                    var queue = queues.QueueCollection.Items.Find(x =>
                        x.LifecycleState == Oci.QueueService.Models.Queue.LifecycleStateEnum.Active
                    );
                    QueueId = queue?.Id!;

                    return queue is not null;
                },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateFunctionAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var network = CreateClient(x => new VirtualNetworkClient(x));
        var vcnDetails = new CreateVcnDetails { CompartmentId = CompartmentId, CidrBlock = "10.0.0.0/16" };
        var vcn = await network
            .CreateVcn(new() { CreateVcnDetails = vcnDetails }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        var subnetDetails = new CreateSubnetDetails
        {
            CompartmentId = CompartmentId,
            VcnId = vcn.Vcn.Id,
            CidrBlock = "10.0.0.0/24",
        };
        var subnet = await network
            .CreateSubnet(new() { CreateSubnetDetails = subnetDetails }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        using var client = CreateClient(x => new FunctionsManagementClient(x));
        var applicationDetails = new CreateApplicationDetails
        {
            CompartmentId = CompartmentId,
            DisplayName = "test-application",
            SubnetIds = [subnet.Subnet.Id],
        };
        var application = await client
            .CreateApplication(
                new() { CreateApplicationDetails = applicationDetails },
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        var functionDetails = new CreateFunctionDetails
        {
            ApplicationId = application.Application.Id,
            DisplayName = "test-function",
            MemoryInMBs = 128,
            SourceDetails = new CreateContainerImageFunctionSourceDetails { Image = "test/test:1" },
        };
        var function = await client
            .CreateFunction(new() { CreateFunctionDetails = functionDetails }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        FunctionId = function.Function.Id;
    }

    private async Task CreateTableAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = CreateClient(x => new NosqlClient(x));
        var details = new CreateTableDetails
        {
            CompartmentId = CompartmentId,
            Name = TableName,
            DdlStatement = $"CREATE TABLE {TableName} (id INTEGER, PRIMARY KEY(id))",
            TableLimits = new()
            {
                MaxReadUnits = 1,
                MaxWriteUnits = 1,
                MaxStorageInGBs = 1,
            },
        };
        _ = await client
            .CreateTable(new() { CreateTableDetails = details }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        await WaitForAsync(
                async () =>
                {
                    var tables = await client
                        .ListTables(new() { CompartmentId = CompartmentId }, cancellationToken: cancellationToken)
                        .ConfigureAwait(false);

                    return tables.TableCollection.Items.Exists(x =>
                        x.LifecycleState == Table.LifecycleStateEnum.Active
                    );
                },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateStreamAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = CreateClient(x => new StreamAdminClient(x));
        var details = new CreateStreamDetails
        {
            CompartmentId = CompartmentId,
            Name = "test-stream",
            Partitions = 1,
        };
        var stream = await client
            .CreateStream(new() { CreateStreamDetails = details }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        StreamId = stream.Stream.Id;
        await WaitForAsync(
                async () =>
                    (
                        await client
                            .GetStream(new() { StreamId = StreamId }, cancellationToken: cancellationToken)
                            .ConfigureAwait(false)
                    )
                        .Stream
                        .LifecycleState == Oci.StreamingService.Models.Stream.LifecycleStateEnum.Active,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateTopicAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = CreateClient(x => new NotificationControlPlaneClient(x));
        var details = new CreateTopicDetails { CompartmentId = CompartmentId, Name = "test-topic" };
        var topic = await client
            .CreateTopic(new() { CreateTopicDetails = details }, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        TopicId = topic.NotificationTopic.TopicId;
    }

    private async Task CreateContainerRepositoryAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Qualified names keep the model namespace of this service out of the usings of this file.
        using var client = CreateClient(x => new Oci.ArtifactsService.ArtifactsClient(x));
        var details = new Oci.ArtifactsService.Models.CreateContainerRepositoryDetails
        {
            CompartmentId = CompartmentId,
            DisplayName = "test-repository",
        };
        var repository = await client
            .CreateContainerRepository(
                new() { CreateContainerRepositoryDetails = details },
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        RepositoryId = repository.ContainerRepository.Id;
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        while (!await condition().ConfigureAwait(false))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken).ConfigureAwait(false);
        }
    }
}
