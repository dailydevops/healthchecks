namespace NetEvolve.HealthChecks.Tests.Unit.Milvus;

using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using global::Grpc.Net.Client;
using global::Milvus.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Milvus;

[TestGroup(nameof(Milvus))]
public sealed class MilvusUnhealthyDescriptionTests
{
    [Test]
    [Arguments("", "Test: The Milvus instance reports that it is not healthy.")]
    [Arguments("maintenance", "Test: maintenance")]
    public async Task CheckHealthAsync_WhenInstanceIsUnhealthy_ShouldExplainTheResult(
        string statusReason,
        string expectedDescription,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var handler = new UnhealthyMilvusHandler(statusReason);
        using var channel = GrpcChannel.ForAddress(
            "http://localhost",
            new GrpcChannelOptions { HttpHandler = handler }
        );
        using var client = new MilvusClient(channel);

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(client)
            .AddHealthChecks()
            .AddMilvus("Test", options => options.Timeout = 10_000);
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);

        // Assert
        var entry = report.Entries["Test"];
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsNull();
            _ = await Assert.That(entry.Description).IsEqualTo(expectedDescription);
        }
    }

    /// <summary>
    /// Answers with a CheckHealthResponse that has a successful status, <c>isHealthy = false</c> and one reason.
    /// </summary>
    private sealed class UnhealthyMilvusHandler(string statusReason) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Field 1 (status): message with the reason in field 2. Field 2 (isHealthy): omitted, so false.
            // Field 3 (reasons): one string.
            var reason = Encoding.UTF8.GetBytes(statusReason);
            byte[] status = [0x12, (byte)reason.Length, .. reason];
            byte[] message = [0x0A, (byte)status.Length, .. status, 0x1A, 0x04, .. "down"u8];

            // gRPC frame: no compression, followed by the message length as a big-endian 32-bit integer.
            byte[] frame = [0x00, 0x00, 0x00, 0x00, (byte)message.Length, .. message];

#pragma warning disable CA2000 // Dispose objects before losing scope
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Version = HttpVersion.Version20,
                RequestMessage = request,
                Content = new ByteArrayContent(frame),
            };
#pragma warning restore CA2000 // Dispose objects before losing scope
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
            response.TrailingHeaders.Add("grpc-status", "0");

            return Task.FromResult(response);
        }
    }
}
