namespace NetEvolve.HealthChecks.Dns;

using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(DnsOptions), true)]
internal sealed partial class DnsHealthCheck
{
    private static async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        DnsOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool isTimelyResponse;
        IPAddress[] addresses;
        try
        {
            // The name of the namespace hides the class `Dns`, so the class needs its full name.
            (isTimelyResponse, addresses) = await System
                .Net.Dns.GetHostAddressesAsync(options.HostName!, cancellationToken)
                .WithTimeoutAsync(options.Timeout, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (SocketException)
        {
            // The message of the exception depends on the operating system and on its language.
            return HealthCheckUnhealthy(failureStatus, name, $"The host name `{options.HostName}` cannot be resolved.");
        }

        if (addresses.Length == 0)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"The host name `{options.HostName}` has no address.");
        }

        var missing = FindMissingAddresses(options.ExpectedAddresses, addresses);
        if (missing.Count > 0)
        {
            return HealthCheckUnhealthy(
                failureStatus,
                name,
                $"The host name `{options.HostName}` does not resolve to: {string.Join(", ", missing)}."
            );
        }

        return HealthCheckState(isTimelyResponse, name);
    }

    /// <summary>
    /// Returns the expected addresses that are not part of the resolved addresses.
    /// </summary>
    internal static List<string> FindMissingAddresses(IEnumerable<string> expected, IPAddress[] resolved) =>
        [.. expected.Where(address => !resolved.Contains(IPAddress.Parse(address)))];
}
