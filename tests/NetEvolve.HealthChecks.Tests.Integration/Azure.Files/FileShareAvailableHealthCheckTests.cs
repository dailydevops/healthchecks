namespace NetEvolve.HealthChecks.Tests.Integration.Azure.Files;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.Files;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// There is no emulator for Azure Files, successful requests are covered by the unit tests.
[TestGroup($"{nameof(Azure)}.{nameof(Files)}")]
[TestGroup("Z02TestGroup")]
public class FileShareAvailableHealthCheckTests : HealthCheckTestBase
{
    [Test]
    public async Task AddFileShareAvailability_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddFileShareAvailability("FilesServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                    options.ShareName = "test-share";
                });
            },
            HealthStatus.Unhealthy, // No ShareServiceClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddFileShareAvailability_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddFileShareAvailability("FilesConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    { "HealthChecks:AzureFileShare:FilesConfigurationUnhealthy:ShareName", "test-share" },
                    {
                        "HealthChecks:AzureFileShare:FilesConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
