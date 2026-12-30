namespace NetEvolve.HealthChecks.Tests.Integration.Azure.IotHub;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Azure.IotHub;
using NetEvolve.HealthChecks.Tests.Integration.Internals;

// There is no emulator for Azure IoT Hub, successful requests are covered by the unit tests.
[TestGroup($"{nameof(Azure)}.{nameof(IotHub)}")]
[TestGroup("Z02TestGroup")]
public class IotHubAvailableHealthCheckTests : HealthCheckTestBase
{
    [Test]
    public async Task AddAzureIotHub_UseOptions_ModeServiceProvider_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks =>
            {
                _ = healthChecks.AddAzureIotHub("IotHubServiceProviderUnhealthy", options =>
                {
                    options.Mode = ClientCreationMode.ServiceProvider;
                });
            },
            HealthStatus.Unhealthy, // No ServiceClient registered
            cancellationToken: cancellationToken
        );

    [Test]
    public async Task AddAzureIotHub_UseConfiguration_ModeDefaultAzureCredentials_Unhealthy(
        CancellationToken cancellationToken = default
    ) =>
        await RunAndVerify(
            healthChecks => healthChecks.AddAzureIotHub("IotHubConfigurationUnhealthy"),
            HealthStatus.Unhealthy, // No address configured
            config =>
            {
                var values = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    {
                        "HealthChecks:AzureIotHub:IotHubConfigurationUnhealthy:Mode",
                        nameof(ClientCreationMode.DefaultAzureCredentials)
                    },
                };
                _ = config.AddInMemoryCollection(values);
            },
            cancellationToken: cancellationToken
        );
}
