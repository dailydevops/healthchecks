namespace NetEvolve.HealthChecks.Tests.Unit.Couchbase;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using global::Couchbase;
using global::Couchbase.Diagnostics;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Couchbase;
using TUnit.Mocks;

[TestGroup(nameof(Couchbase))]
public sealed class CouchbasePingReportTests
{
    [Test]
    [Arguments(new ServiceState[0], false)]
    [Arguments(new[] { ServiceState.Ok, ServiceState.Ok }, true)]
    [Arguments(new[] { ServiceState.Ok, ServiceState.Error }, false)]
    public async Task DefaultCommandAsync_WhenPingReports_ReturnsExpected(
        ServiceState[] states,
        bool expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var endpoints = states
            .Select(state =>
            {
                var endpoint = IEndpointDiagnostics.Mock();
                _ = endpoint.State.Returns(state);
                return (IEndpointDiagnostics)endpoint;
            })
            .ToArray();
        var report = IPingReport.Mock();
        _ = report.Services.Returns(new Dictionary<string, IEnumerable<IEndpointDiagnostics>> { ["kv"] = endpoints });
        var cluster = ICluster.Mock();
        _ = cluster.PingAsync(Any<PingOptions?>()).Returns(report);

        // Act
        var result = await CouchbaseHealthCheck.DefaultCommandAsync(cluster, cancellationToken);

        // Assert
        _ = await Assert.That(result).IsEqualTo(expected);
    }
}
