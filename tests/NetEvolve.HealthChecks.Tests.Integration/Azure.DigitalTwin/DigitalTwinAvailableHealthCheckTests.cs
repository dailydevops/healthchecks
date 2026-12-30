namespace NetEvolve.HealthChecks.Tests.Integration.Azure.DigitalTwin;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.DigitalTwin;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// There is no emulator for Azure Digital Twins, successful requests are covered by the unit tests.
[TestGroup($"{nameof(Azure)}.{nameof(DigitalTwin)}")]
[TestGroup("Z02TestGroup")]
public class DigitalTwinAvailableHealthCheckTests : HealthCheckTestBase
{
    [Test]
    public async Task AddAzureDigitalTwin_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureDigitalTwin("DigitalTwinServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                });
            },
            HealthStatus.Unhealthy, // No DigitalTwinsClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureDigitalTwin_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureDigitalTwin("DigitalTwinConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureDigitalTwin:DigitalTwinConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
