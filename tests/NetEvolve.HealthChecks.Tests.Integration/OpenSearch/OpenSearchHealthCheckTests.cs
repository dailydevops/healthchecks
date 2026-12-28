namespace NetEvolve.HealthChecks.Tests.Integration.OpenSearch;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::OpenSearch.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.OpenSearch;

[TestGroup(nameof(OpenSearch))]
[TestGroup("Z03TestGroup")]
[ClassDataSource<OpenSearchContainer>(Shared = SharedType.PerClass)]
public class OpenSearchHealthCheckTests : HealthCheckTestBase
{
    private readonly OpenSearchContainer _database;

    public OpenSearchHealthCheckTests(OpenSearchContainer database) => _database = database;

    [Test]
    public async Task AddOpenSearch_UseOptions_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenSearch("TestContainerHealthy", options =>
                {
                    options.ConnectionStrings.Add(_database.GetConnectionString());
                    options.Mode = OpenSearchClientCreationMode.UsernameAndPassword;
                    options.AllowInsecureCertificates = true;
                    options.Username = OpenSearchContainer.Username;
                    options.Password = OpenSearchContainer.Password;
                    options.Timeout = 10000;
                });
            },
            HealthStatus.Healthy,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenSearch_UseOptionsServiceProvider_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => _ = healthChecks.AddOpenSearch("TestContainerHealthy", options => options.Timeout = 10000),
            HealthStatus.Healthy,
            serviceBuilder: builder =>
            {
                _ = builder.AddSingleton(_ =>
                {
                    var uri = new Uri(_database.GetConnectionString());
                    var settings = new ConnectionSettings(uri)
                        .BasicAuthentication(OpenSearchContainer.Username, OpenSearchContainer.Password)
                        .ServerCertificateValidationCallback((_1, _2, _3, _4) => true);

                    return new OpenSearchClient(settings);
                });
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenSearch_UseOptions_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddOpenSearch("TestContainerDegraded", options =>
                {
                    options.ConnectionStrings.Add(_database.GetConnectionString());
                    options.Mode = OpenSearchClientCreationMode.UsernameAndPassword;
                    options.AllowInsecureCertificates = true;
                    options.Username = OpenSearchContainer.Username;
                    options.Password = OpenSearchContainer.Password;
                    options.Timeout = 0;
                });
            },
            HealthStatus.Degraded,
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenSearch_UseConfiguration_Healthy(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenSearch("TestContainerHealthy"),
            HealthStatus.Healthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    {
                        "HealthChecks:OpenSearch:TestContainerHealthy:ConnectionStrings:0",
                        _database.GetConnectionString()
                    },
                    { "HealthChecks:OpenSearch:TestContainerHealthy:Mode", "UsernameAndPassword" },
                    { "HealthChecks:OpenSearch:TestContainerHealthy:AllowInsecureCertificates", "true" },
                    { "HealthChecks:OpenSearch:TestContainerHealthy:Username", OpenSearchContainer.Username },
                    { "HealthChecks:OpenSearch:TestContainerHealthy:Password", OpenSearchContainer.Password },
                    { "HealthChecks:OpenSearch:TestContainerHealthy:Timeout", "10000" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenSearch_UseConfiguration_Degraded(CancellationToken cancellationToken = default) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenSearch("TestContainerDegraded"),
            HealthStatus.Degraded,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    {
                        "HealthChecks:OpenSearch:TestContainerDegraded:ConnectionStrings:0",
                        _database.GetConnectionString()
                    },
                    { "HealthChecks:OpenSearch:TestContainerDegraded:Mode", "UsernameAndPassword" },
                    { "HealthChecks:OpenSearch:TestContainerDegraded:AllowInsecureCertificates", "true" },
                    { "HealthChecks:OpenSearch:TestContainerDegraded:Username", OpenSearchContainer.Username },
                    { "HealthChecks:OpenSearch:TestContainerDegraded:Password", OpenSearchContainer.Password },
                    { "HealthChecks:OpenSearch:TestContainerDegraded:Timeout", "0" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenSearch_UseConfiguration_ConnectionStringEmpty_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenSearch("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenSearch:TestNoValues:ConnectionStrings:0", "" },
                    { "HealthChecks:OpenSearch:TestNoValues:Mode", "UsernameAndPassword" },
                    { "HealthChecks:OpenSearch:TestNoValues:Username", "admin" },
                    { "HealthChecks:OpenSearch:TestNoValues:Password", "admin" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddOpenSearch_UseConfiguration_TimeoutMinusTwo_ThrowException(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddOpenSearch("TestNoValues"),
            HealthStatus.Unhealthy,
            config =>
            {
                var values = new Dictionary<string, string?>
                {
                    { "HealthChecks:OpenSearch:TestNoValues:ConnectionStrings:0", _database.GetConnectionString() },
                    { "HealthChecks:OpenSearch:TestNoValues:Mode", "UsernameAndPassword" },
                    { "HealthChecks:OpenSearch:TestNoValues:Username", "admin" },
                    { "HealthChecks:OpenSearch:TestNoValues:Password", "admin" },
                    { "HealthChecks:OpenSearch:TestNoValues:Timeout", "-2" },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
