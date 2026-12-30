namespace NetEvolve.HealthChecks.SendGrid;

using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using global::SendGrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.Tasks;
using SourceGenerator.Attributes;

[ConfigurableHealthCheck(typeof(SendGridOptions), acceptDefaultConfiguration: true)]
internal sealed partial class SendGridHealthCheck
{
    private async ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(
        string name,
        HealthStatus failureStatus,
        SendGridOptions options,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = string.IsNullOrWhiteSpace(options.KeyedService)
            ? _serviceProvider.GetRequiredService<ISendGridClient>()
            : _serviceProvider.GetRequiredKeyedService<ISendGridClient>(options.KeyedService);

        var (isTimelyResponse, response) = await client
            .RequestAsync(BaseClient.Method.GET, urlPath: "scopes", cancellationToken: cancellationToken)
            .WithTimeoutAsync(options.Timeout, cancellationToken)
            .ConfigureAwait(false);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            return HealthCheckUnhealthy(failureStatus, name, $"Unexpected status code: {response.StatusCode}.");
        }

        var content = await response.Body.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var document = JsonDocument.Parse(content);
        if (!document.RootElement.GetProperty("scopes").EnumerateArray().Any(x => x.ValueEquals("mail.send")))
        {
            return HealthCheckUnhealthy(failureStatus, name, "The API key is not allowed to send mails.");
        }

        return HealthCheckState(isTimelyResponse, name);
    }
}
