namespace NetEvolve.HealthChecks.Tests.Integration.GCP.Spanner;

using System;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using global::Grpc.Core;
using Google.Cloud.Spanner.Admin.Database.V1;
using Google.Cloud.Spanner.Admin.Instance.V1;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Interfaces;

public sealed class SpannerEmulator : IAsyncInitializer, IAsyncDisposable
{
    private const int GrpcPort = 9010;
    private const string Project = "projects/test-project";
    private const string InstanceName = $"{Project}/instances/test-instance";

    private readonly IContainer _container = new ContainerBuilder(
        /*dockerimage*/"gcr.io/cloud-spanner-emulator/emulator:1.5.63"
    )
        .WithPortBinding(GrpcPort, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Cloud Spanner emulator running"))
        .WithLogger(NullLogger.Instance)
        .Build();

    public string ConnectionString =>
        $"Data Source={InstanceName}/databases/test-database;EmulatorDetection={nameof(Google.Api.Gax.EmulatorDetection.EmulatorOnly)}";

    public async ValueTask DisposeAsync() => await _container.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);

        var endpoint = $"{_container.Hostname}:{_container.GetMappedPublicPort(GrpcPort)}";

        // The connection string has no option for an unencrypted endpoint, the client only reads this variable.
        Environment.SetEnvironmentVariable("SPANNER_EMULATOR_HOST", endpoint);

        var instances = await new InstanceAdminClientBuilder
        {
            Endpoint = endpoint,
            ChannelCredentials = ChannelCredentials.Insecure,
        }
            .BuildAsync()
            .ConfigureAwait(false);
        var instance = new Instance
        {
            Config = $"{Project}/instanceConfigs/emulator-config",
            DisplayName = "Test",
            NodeCount = 1,
        };
        var instanceOperation = await instances
            .CreateInstanceAsync(Project, "test-instance", instance)
            .ConfigureAwait(false);
        _ = await instanceOperation.PollUntilCompletedAsync().ConfigureAwait(false);

        var databases = await new DatabaseAdminClientBuilder
        {
            Endpoint = endpoint,
            ChannelCredentials = ChannelCredentials.Insecure,
        }
            .BuildAsync()
            .ConfigureAwait(false);
        var databaseOperation = await databases
            .CreateDatabaseAsync(InstanceName, "CREATE DATABASE `test-database`")
            .ConfigureAwait(false);
        _ = await databaseOperation.PollUntilCompletedAsync().ConfigureAwait(false);
    }
}
