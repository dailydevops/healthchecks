namespace NetEvolve.HealthChecks.Tests.Integration.Azure.DataLake;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DataLake;

[TestGroup($"{nameof(Azure)}.{nameof(DataLake)}")]
[ClassDataSource<DataLakeEmulator>(Shared = SharedType.PerClass)]
[TestGroup("Z02TestGroup")]
public class DataLakeFileSystemAvailableHealthCheckTests : HealthCheckTestBase
{
    private readonly DataLakeEmulator _container;

    public DataLakeFileSystemAvailableHealthCheckTests(DataLakeEmulator container) => _container = container;

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeServiceProviderHealthy", options =>
                {
                    options.FileSystemName = "test";
                    options.Mode = DataLakeClientCreationMode.ServiceProvider;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeServiceProvider_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeServiceProviderDegraded", options =>
                {
                    options.FileSystemName = "test";
                    options.Mode = DataLakeClientCreationMode.ServiceProvider;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            serviceBuilder: services => services.AddSingleton(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability(
                    "DataLakeServiceProviderNotExistsUnhealthy",
                    options =>
                    {
                        options.FileSystemName = "notexists";
                        options.Mode = DataLakeClientCreationMode.ServiceProvider;
                        options.Timeout = 0;
                    }
                );
            },
            HealthStatus.Unhealthy,
            serviceBuilder: services => services.AddSingleton(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptionsWithAdditionalConfiguration_ModeServiceProvider_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability(
                    "DataLakeServiceProviderWithConfigurationHealthy",
                    options =>
                    {
                        options.FileSystemName = "test";
                        options.Mode = DataLakeClientCreationMode.ServiceProvider;
                        options.ConfigureClientOptions = clientOptions => clientOptions.Retry.MaxRetries = 0;
                        options.Timeout = 10000; // Set a reasonable timeout
                    }
                );
            },
            HealthStatus.Healthy,
            serviceBuilder: services => services.AddSingleton(_ => _container.CreateClient()),
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeConnectionString_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeConnectionStringHealthy", options =>
                {
                    options.FileSystemName = "test";
                    options.ConnectionString = _container.ConnectionString;
                    options.ConfigureClientOptions = _container.Configure;
                    options.Mode = DataLakeClientCreationMode.ConnectionString;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeConnectionString_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeConnectionStringDegraded", options =>
                {
                    options.FileSystemName = "test";
                    options.ConnectionString = _container.ConnectionString;
                    options.ConfigureClientOptions = _container.Configure;
                    options.Mode = DataLakeClientCreationMode.ConnectionString;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeSharedKey_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeSharedKeyHealthy", options =>
                {
                    options.FileSystemName = "test";
                    options.AccountKey = _container.AccountKey;
                    options.AccountName = _container.AccountName;
                    options.Mode = DataLakeClientCreationMode.SharedKey;
                    options.ServiceUri = _container.ServiceEndpoint;
                    options.ConfigureClientOptions = _container.Configure;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeSharedKey_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeSharedKeyDegraded", options =>
                {
                    options.FileSystemName = "test";
                    options.AccountKey = _container.AccountKey;
                    options.AccountName = _container.AccountName;
                    options.Mode = DataLakeClientCreationMode.SharedKey;
                    options.Timeout = 0;
                    options.ServiceUri = _container.ServiceEndpoint;
                    options.ConfigureClientOptions = _container.Configure;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeAzureSasCredential_Healthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeAzureSasCredentialHealthy", options =>
                {
                    options.FileSystemName = "test";
                    options.Mode = DataLakeClientCreationMode.AzureSasCredential;
                    options.ServiceUri = _container.AccountSasUri;
                    options.ConfigureClientOptions = _container.Configure;
                    options.Timeout = 10000; // Set a reasonable timeout
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddDataLakeFileSystemAvailability_UseOptions_ModeAzureSasCredential_Degraded(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddDataLakeFileSystemAvailability("DataLakeAzureSasCredentialDegraded", options =>
                {
                    options.FileSystemName = "test";
                    options.Mode = DataLakeClientCreationMode.AzureSasCredential;
                    options.ServiceUri = _container.AccountSasUri;
                    options.ConfigureClientOptions = _container.Configure;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );
}
