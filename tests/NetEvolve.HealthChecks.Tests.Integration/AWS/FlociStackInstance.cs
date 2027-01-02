namespace NetEvolve.HealthChecks.Tests.Integration.AWS;

using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Amazon.CloudWatch;
using Amazon.CloudWatch.Model;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.EC2;
using Amazon.EC2.Model;
using Amazon.KeyManagementService;
using Amazon.KeyManagementService.Model;
using Amazon.Kinesis;
using Amazon.Kinesis.Model;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Amazon.SimpleNotificationService;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Amazon.SQS;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Floci;
using TestContainer = Testcontainers.Floci.FlociContainer;

public sealed class FlociStackInstance : IAsyncInitializer, IAsyncDisposable
{
    /// <summary>Access Key</summary>
    /// <see href="https://docs.aws.amazon.com/STS/latest/APIReference/API_GetAccessKeyInfo.html" />
    internal const string AccessKey = FlociBuilder.AccessKey;
    internal const string SecretKey = FlociBuilder.SecretKey;
    internal const string BucketName = "test-bucket";
    internal const string TopicName = "test-topic";
    internal const string QueueName = "test-queue";
    internal const string TableName = "test-table";
    internal const string AlarmName = "test-alarm";
    internal const string KeyAlias = "alias/test-key";
    internal const string DisabledKeyAlias = "alias/disabled-key";
    internal const string EventBusName = "test-bus";
    internal const string RepositoryName = "test-repository";
    internal static readonly DateTimeOffset CertificateExpiresOn = new(2099, 12, 31, 0, 0, 0, TimeSpan.Zero);
    internal const string StreamName = "test-stream";
    internal const string ParameterName = "test-parameter";
    internal const string SecretName = "test-secret";
    internal const string DeletedSecretName = "deleted-secret";

    private readonly TestContainer _container = new FlociBuilder(
        /*dockerimage*/"floci/floci:2.8.0"
    )
        .WithLogger(NullLogger.Instance)
        .WithEnvironment("AWS_ACCESS_KEY_ID", AccessKey)
        .WithEnvironment("AWS_SECRET_ACCESS_KEY", SecretKey)
        .Build();

    internal string ConnectionString => _container.GetConnectionString();

    internal string Subscription { get; private set; } = default!;

    internal string CertificateArn { get; private set; } = default!;

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;

        await _container.StartAsync(cancellationToken).ConfigureAwait(false);

        await Task.WhenAll(
                CreateEC2DEfaults(cancellationToken),
                CreateSNSDefaults(cancellationToken),
                CreateSQSDefaults(cancellationToken),
                CreateS3Defaults(cancellationToken),
                CreateDynamoDBDefaults(cancellationToken),
                CreateSecretsManagerDefaults(cancellationToken),
                CreateSystemsManagerDefaults(cancellationToken),
                CreateKinesisDefaults(cancellationToken),
                CreateKMSDefaults(cancellationToken),
                CreateECRDefaults(cancellationToken),
                CreateEventBridgeDefaults(cancellationToken),
                CreateCertificateManagerDefaults(cancellationToken),
                CreateCloudWatchDefaults(cancellationToken)
            )
            .ConfigureAwait(false);
    }

    internal async Task<DisposableSubscription> CreateNumberOfSubscriptions(
        string topicName,
        int numberOfSubscriptions,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = new AmazonSimpleNotificationServiceClient(
            AccessKey,
            SecretKey,
            new AmazonSimpleNotificationServiceConfig { ServiceURL = ConnectionString }
        );
        var topic = await client.CreateTopicAsync(topicName, cancellationToken).ConfigureAwait(false);

        var subscription = await client.SubscribeAsync(
            topic.TopicArn,
            "email",
            $"Test{1:D6}@example.com",
            cancellationToken
        );

        if (numberOfSubscriptions > 1)
        {
            for (var i = 2; i <= numberOfSubscriptions; i++)
            {
                _ = await client.SubscribeAsync(topic.TopicArn, "email", $"Test{i:D6}@example.com", cancellationToken);
            }
        }

        return new DisposableSubscription(client, topic.TopicArn, subscription.SubscriptionArn);
    }

    private async Task CreateSNSDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Create SNS Topic & Subscription
        using var snsClient = new AmazonSimpleNotificationServiceClient(
            AccessKey,
            SecretKey,
            new AmazonSimpleNotificationServiceConfig { ServiceURL = ConnectionString }
        );

        var topic = await snsClient.CreateTopicAsync(TopicName, cancellationToken).ConfigureAwait(false);
        var subscription = await snsClient.SubscribeAsync(
            topic.TopicArn,
            "email",
            "test@example.com",
            cancellationToken
        );
        Subscription = subscription
            .SubscriptionArn.Replace(topic.TopicArn, string.Empty, StringComparison.Ordinal)
            .Trim(':');
    }

    private async Task CreateSQSDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            // Create SQS Queue
            using var sqsClient = new AmazonSQSClient(
                AccessKey,
                SecretKey,
                new AmazonSQSConfig { ServiceURL = ConnectionString }
            );
            _ = await sqsClient.CreateQueueAsync(QueueName, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Ignore
        }
    }

    private async Task CreateS3Defaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            // Create S3 Bucket
            using var s3Client = new AmazonS3Client(
                AccessKey,
                SecretKey,
                new AmazonS3Config { ServiceURL = ConnectionString, ForcePathStyle = true }
            );

            var putBucketRequest = new PutBucketRequest { BucketName = BucketName };
            _ = await s3Client.PutBucketAsync(putBucketRequest, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Ignore
        }
    }

    internal async Task CreateEC2InstanceAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var ec2Client = new AmazonEC2Client(
            AccessKey,
            SecretKey,
            new AmazonEC2Config { ServiceURL = ConnectionString }
        );

        // Ensure the key pair exists
        try
        {
            _ = await ec2Client
                .CreateKeyPairAsync(new CreateKeyPairRequest { KeyName = "development" }, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            // Key pair may already exist; ignore
        }
    }

    private async Task CreateEC2DEfaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await CreateEC2InstanceAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Ignore
        }
    }

    private async Task CreateDynamoDBDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            // Create DynamoDB Table
            using var dynamoDbClient = new AmazonDynamoDBClient(
                AccessKey,
                SecretKey,
                new AmazonDynamoDBConfig { ServiceURL = ConnectionString }
            );

            var createTableRequest = new CreateTableRequest
            {
                TableName = TableName,
                KeySchema = [new KeySchemaElement { AttributeName = "Id", KeyType = Amazon.DynamoDBv2.KeyType.HASH }],
                AttributeDefinitions =
                [
                    new AttributeDefinition { AttributeName = "Id", AttributeType = ScalarAttributeType.S },
                ],
                BillingMode = BillingMode.PAY_PER_REQUEST,
            };
            _ = await dynamoDbClient.CreateTableAsync(createTableRequest, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Ignore
        }
    }

    private async Task CreateCloudWatchDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            // Create CloudWatch Alarm
            using var cloudWatchClient = new AmazonCloudWatchClient(
                AccessKey,
                SecretKey,
                new AmazonCloudWatchConfig { ServiceURL = ConnectionString }
            );

            var putMetricAlarmRequest = new PutMetricAlarmRequest
            {
                AlarmName = AlarmName,
                Namespace = "AWS/EC2",
                MetricName = "CPUUtilization",
                Statistic = Statistic.Average,
                Period = 60,
                EvaluationPeriods = 1,
                Threshold = 80,
                ComparisonOperator = Amazon.CloudWatch.ComparisonOperator.GreaterThanThreshold,
            };
            _ = await cloudWatchClient
                .PutMetricAlarmAsync(putMetricAlarmRequest, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            // Ignore
        }
    }

    private async Task CreateSecretsManagerDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = new AmazonSecretsManagerClient(
            AccessKey,
            SecretKey,
            new AmazonSecretsManagerConfig { ServiceURL = ConnectionString }
        );
        _ = await client
            .CreateSecretAsync(new CreateSecretRequest { Name = SecretName, SecretString = "test" }, cancellationToken)
            .ConfigureAwait(false);
        _ = await client
            .CreateSecretAsync(
                new CreateSecretRequest { Name = DeletedSecretName, SecretString = "test" },
                cancellationToken
            )
            .ConfigureAwait(false);
        _ = await client
            .DeleteSecretAsync(new DeleteSecretRequest { SecretId = DeletedSecretName }, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task CreateSystemsManagerDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = new AmazonSimpleSystemsManagementClient(
            AccessKey,
            SecretKey,
            new AmazonSimpleSystemsManagementConfig { ServiceURL = ConnectionString }
        );
        _ = await client
            .PutParameterAsync(
                new PutParameterRequest
                {
                    Name = ParameterName,
                    Value = "test",
                    Type = ParameterType.String,
                },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateKinesisDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = new AmazonKinesisClient(
            AccessKey,
            SecretKey,
            new AmazonKinesisConfig { ServiceURL = ConnectionString }
        );
        _ = await client
            .CreateStreamAsync(new CreateStreamRequest { StreamName = StreamName, ShardCount = 1 }, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task CreateEventBridgeDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Qualified names keep the model namespace of this service out of the usings of this file.
        using var client = new Amazon.EventBridge.AmazonEventBridgeClient(
            AccessKey,
            SecretKey,
            new Amazon.EventBridge.AmazonEventBridgeConfig { ServiceURL = ConnectionString }
        );
        _ = await client
            .CreateEventBusAsync(
                new Amazon.EventBridge.Model.CreateEventBusRequest { Name = EventBusName },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateECRDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Qualified names keep the model namespace of this service out of the usings of this file.
        using var client = new Amazon.ECR.AmazonECRClient(
            AccessKey,
            SecretKey,
            new Amazon.ECR.AmazonECRConfig { ServiceURL = ConnectionString }
        );
        _ = await client
            .CreateRepositoryAsync(
                new Amazon.ECR.Model.CreateRepositoryRequest { RepositoryName = RepositoryName },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private async Task CreateCertificateManagerDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A fixed expiry date keeps the message of the health check stable.
        using var key = System.Security.Cryptography.RSA.Create(2048);
        var request = new System.Security.Cryptography.X509Certificates.CertificateRequest(
            "CN=healthchecks.invalid",
            key,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1
        );
        using var certificate = request.CreateSelfSigned(
            new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero),
            CertificateExpiresOn
        );
        using var certificatePem = new MemoryStream(Encoding.ASCII.GetBytes(certificate.ExportCertificatePem()));
        using var keyPem = new MemoryStream(Encoding.ASCII.GetBytes(key.ExportPkcs8PrivateKeyPem()));

        // Qualified names keep the model namespace of this service out of the usings of this file.
        using var client = new Amazon.CertificateManager.AmazonCertificateManagerClient(
            AccessKey,
            SecretKey,
            new Amazon.CertificateManager.AmazonCertificateManagerConfig { ServiceURL = ConnectionString }
        );
        var response = await client
            .ImportCertificateAsync(
                new Amazon.CertificateManager.Model.ImportCertificateRequest
                {
                    Certificate = certificatePem,
                    PrivateKey = keyPem,
                },
                cancellationToken
            )
            .ConfigureAwait(false);
        CertificateArn = response.CertificateArn;
    }

    private async Task CreateKMSDefaults(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var client = new AmazonKeyManagementServiceClient(
            AccessKey,
            SecretKey,
            new AmazonKeyManagementServiceConfig { ServiceURL = ConnectionString }
        );
        foreach (var alias in new[] { KeyAlias, DisabledKeyAlias })
        {
            var key = await client.CreateKeyAsync(new CreateKeyRequest(), cancellationToken).ConfigureAwait(false);
            _ = await client
                .CreateAliasAsync(
                    new CreateAliasRequest { AliasName = alias, TargetKeyId = key.KeyMetadata.KeyId },
                    cancellationToken
                )
                .ConfigureAwait(false);

            if (alias == DisabledKeyAlias)
            {
                _ = await client
                    .DisableKeyAsync(new DisableKeyRequest { KeyId = key.KeyMetadata.KeyId }, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }
}
