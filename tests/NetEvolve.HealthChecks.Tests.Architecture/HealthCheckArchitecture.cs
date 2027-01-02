namespace NetEvolve.HealthChecks.Tests.Architecture;

using System;
using System.Threading;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

internal static class HealthCheckArchitecture
{
    // TIP: load your architecture once at the start to maximize performance of your tests
    private static readonly Lazy<Architecture> _instance = new Lazy<Architecture>(
        LoadArchitecture,
        LazyThreadSafetyMode.PublicationOnly
    );

    public static Architecture Instance => _instance.Value;

    private static Architecture LoadArchitecture()
    {
        System.Reflection.Assembly[] assemblies =
        [
            // Apache
            typeof(Apache.ActiveMq.ActiveMqHealthCheck).Assembly,
            typeof(Apache.Kafka.KafkaHealthCheck).Assembly,
            typeof(Apache.Pulsar.PulsarHealthCheck).Assembly,
            typeof(Apache.RocketMQ.RocketMQHealthCheck).Assembly,
            typeof(Apache.Solr.SolrHealthCheck).Assembly,
            // AWS
            typeof(AWS.CertificateManager.CertificateManagerHealthCheck).Assembly,
            typeof(AWS.CloudWatch.CloudWatchHealthCheck).Assembly,
            typeof(AWS.EC2.ElasticComputeCloudHealthCheck).Assembly,
            typeof(AWS.DynamoDB.DynamoDbHealthCheck).Assembly,
            typeof(AWS.EventBridge.EventBridgeHealthCheck).Assembly,
            typeof(AWS.ECR.ElasticContainerRegistryHealthCheck).Assembly,
            typeof(AWS.Kinesis.KinesisHealthCheck).Assembly,
            typeof(AWS.KMS.KeyManagementServiceHealthCheck).Assembly,
            typeof(AWS.S3.SimpleStorageServiceHealthCheck).Assembly,
            typeof(AWS.SecretsManager.SecretsManagerHealthCheck).Assembly,
            typeof(AWS.SNS.SimpleNotificationServiceHealthCheck).Assembly,
            typeof(AWS.SQS.SimpleQueueServiceHealthCheck).Assembly,
            typeof(AWS.SystemsManager.SystemsManagerHealthCheck).Assembly,
            // Azure
            typeof(Azure.AppConfiguration.AppConfigurationHealthCheck).Assembly,
            typeof(Azure.ApplicationInsights.ApplicationInsightsAvailabilityHealthCheck).Assembly,
            typeof(Azure.Blobs.BlobContainerAvailableHealthCheck).Assembly,
            typeof(Azure.ContainerRegistry.ContainerRegistryAvailableHealthCheck).Assembly,
            typeof(Azure.CosmosDB.CosmosDbAvailableHealthCheck).Assembly,
            typeof(Azure.DataLake.DataLakeFileSystemAvailableHealthCheck).Assembly,
            typeof(Azure.DigitalTwin.DigitalTwinAvailableHealthCheck).Assembly,
            typeof(Azure.EventHubs.EventHubsHealthCheck).Assembly,
            typeof(Azure.Files.FileShareAvailableHealthCheck).Assembly,
            typeof(Azure.IotHub.IotHubAvailableHealthCheck).Assembly,
            typeof(Azure.KeyVault.KeyVaultSecretAvailableHealthCheck).Assembly,
            typeof(Azure.Kusto.KustoAvailableHealthCheck).Assembly,
            typeof(Azure.MonitorLogs.MonitorLogsAvailableHealthCheck).Assembly,
            typeof(Azure.Queues.QueueClientAvailableHealthCheck).Assembly,
            typeof(Azure.Search.SearchAvailableHealthCheck).Assembly,
            typeof(Azure.ServiceBus.ServiceBusQueueHealthCheck).Assembly,
            typeof(Azure.Tables.TableClientAvailableHealthCheck).Assembly,
            // GCP
            typeof(GCP.ArtifactRegistry.ArtifactRegistryHealthCheck).Assembly,
            typeof(GCP.BigQuery.BigQueryHealthCheck).Assembly,
            typeof(GCP.Bigtable.BigtableHealthCheck).Assembly,
            typeof(GCP.Firestore.FirestoreHealthCheck).Assembly,
            typeof(GCP.PubSub.PubSubHealthCheck).Assembly,
            typeof(GCP.SecretManager.SecretManagerHealthCheck).Assembly,
            typeof(GCP.Spanner.SpannerHealthCheck).Assembly,
            typeof(GCP.Storage.CloudStorageHealthCheck).Assembly,
            // OCI
            typeof(OCI.ContainerRegistry.ContainerRegistryHealthCheck).Assembly,
            typeof(OCI.Functions.FunctionsHealthCheck).Assembly,
            typeof(OCI.KeyManagement.KeyManagementHealthCheck).Assembly,
            typeof(OCI.NoSQL.NoSQLHealthCheck).Assembly,
            typeof(OCI.Notifications.NotificationsHealthCheck).Assembly,
            typeof(OCI.ObjectStorage.ObjectStorageHealthCheck).Assembly,
            typeof(OCI.Queue.QueueHealthCheck).Assembly,
            typeof(OCI.Secrets.SecretsHealthCheck).Assembly,
            typeof(OCI.Streaming.StreamingHealthCheck).Assembly,
            // others
            typeof(ArangoDb.ArangoDbHealthCheck).Assembly,
            typeof(Cassandra.CassandraHealthCheck).Assembly,
            typeof(ClickHouse.ClickHouseHealthCheck).Assembly,
            typeof(CockroachDb.CockroachDbHealthCheck).Assembly,
            typeof(Consul.ConsulHealthCheck).Assembly,
            typeof(Couchbase.CouchbaseHealthCheck).Assembly,
            typeof(CouchDb.CouchDbHealthCheck).Assembly,
            typeof(Dapr.DaprHealthCheck).Assembly,
            typeof(DB2.DB2HealthCheck).Assembly,
            typeof(Dns.DnsHealthCheck).Assembly,
            typeof(DuckDB.DuckDBHealthCheck).Assembly,
            typeof(Elasticsearch.ElasticsearchHealthCheck).Assembly,
            typeof(KurrentDb.KurrentDbHealthCheck).Assembly,
            typeof(Firebird.FirebirdHealthCheck).Assembly,
            typeof(Garnet.GarnetHealthCheck).Assembly,
            typeof(IbmMQ.IbmMQHealthCheck).Assembly,
            typeof(Grpc.GrpcHealthCheck).Assembly,
            typeof(Http.HttpHealthCheck).Assembly,
            typeof(InfluxDB.InfluxDBHealthCheck).Assembly,
            typeof(JanusGraph.JanusGraphHealthCheck).Assembly,
            typeof(Keycloak.KeycloakHealthCheck).Assembly,
            typeof(Kubernetes.KubernetesHealthCheck).Assembly,
            typeof(LiteDB.LiteDBHealthCheck).Assembly,
            typeof(MariaDb.MariaDbHealthCheck).Assembly,
            typeof(Meilisearch.MeilisearchHealthCheck).Assembly,
            typeof(Milvus.MilvusHealthCheck).Assembly,
            typeof(Minio.MinioHealthCheck).Assembly,
            typeof(MongoDb.MongoDbHealthCheck).Assembly,
            typeof(Mosquitto.MosquittoHealthCheck).Assembly,
            typeof(MySql.MySqlHealthCheck).Assembly,
            typeof(MySql.Devart.MySqlDevartHealthCheck).Assembly,
            typeof(MySql.Connector.MySqlHealthCheck).Assembly,
            typeof(NATS.NatsHealthCheck).Assembly,
            typeof(Neo4j.Neo4jHealthCheck).Assembly,
            typeof(Npgsql.NpgsqlHealthCheck).Assembly,
            typeof(Npgsql.Devart.NpgsqlDevartHealthCheck).Assembly,
            typeof(OpenSearch.OpenSearchHealthCheck).Assembly,
            typeof(Odbc.OdbcHealthCheck).Assembly,
            typeof(Ollama.OllamaHealthCheck).Assembly,
            typeof(Oracle.OracleHealthCheck).Assembly,
            typeof(Oracle.Devart.OracleDevartHealthCheck).Assembly,
            typeof(RabbitMQ.RabbitMQHealthCheck).Assembly,
            typeof(RavenDb.RavenDbHealthCheck).Assembly,
            typeof(Redis.RedisHealthCheck).Assembly,
            typeof(Redpanda.RedpandaHealthCheck).Assembly,
            typeof(Qdrant.QdrantHealthCheck).Assembly,
            typeof(QuestDB.QuestDBHealthCheck).Assembly,
            typeof(SendGrid.SendGridHealthCheck).Assembly,
            typeof(Seq.SeqHealthCheck).Assembly,
            typeof(Sftp.SftpHealthCheck).Assembly,
            typeof(Smtp.SmtpHealthCheck).Assembly,
            typeof(SQLite.SQLiteHealthCheck).Assembly,
            typeof(SQLite.Devart.SQLiteDevartHealthCheck).Assembly,
            typeof(SQLite.Legacy.SQLiteLegacyHealthCheck).Assembly,
            typeof(SqlServer.SqlServerHealthCheck).Assembly,
            typeof(SqlServer.Devart.SqlServerDevartHealthCheck).Assembly,
            typeof(SqlServer.Legacy.SqlServerLegacyHealthCheck).Assembly,
            typeof(SystemResources.DiskSpaceHealthCheck).Assembly,
            typeof(SslCertificate.SslCertificateHealthCheck).Assembly,
            typeof(Temporal.TemporalHealthCheck).Assembly,
            typeof(Typesense.TypesenseHealthCheck).Assembly,
            typeof(Vault.VaultHealthCheck).Assembly,
            typeof(Weaviate.WeaviateHealthCheck).Assembly,
        ];

        return new ArchLoader()
            .LoadAssembliesRecursively(assemblies, x =>
                x.Name.Name.StartsWith("NetEvolve.HealthChecks", StringComparison.OrdinalIgnoreCase)
                    ? FilterResult.LoadAndContinue
                    : FilterResult.SkipAndContinue
            )
            .Build();
    }
}
