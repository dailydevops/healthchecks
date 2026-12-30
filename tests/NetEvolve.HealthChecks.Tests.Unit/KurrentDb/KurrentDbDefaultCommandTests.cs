namespace NetEvolve.HealthChecks.Tests.Unit.KurrentDb;

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using KurrentDB.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.KurrentDb;

[TestGroup(nameof(KurrentDb))]
public sealed class KurrentDbDefaultCommandTests
{
    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenUserMayNotReadAllStream_ReturnsHealthy(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Act
        var entry = await CheckAsync(denyStreamReads: false, cancellationToken);

        // Assert
        _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Healthy);
    }

    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenServerDeniesEveryRead_ReportsTheException(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Act
        var entry = await CheckAsync(denyStreamReads: true, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(entry.Status).IsEqualTo(HealthStatus.Unhealthy);
            _ = await Assert.That(entry.Exception).IsNotNull();
        }
    }

    private static async Task<HealthReportEntry> CheckAsync(bool denyStreamReads, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = KurrentDBClientSettings.Create("kurrentdb://localhost:2113?tls=false");
        settings.CreateHttpMessageHandler = () => new RestrictedServerHandler(denyStreamReads);
        await using var client = new KurrentDBClient(settings);

        var services = new ServiceCollection();
        _ = services
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(client)
            .AddHealthChecks()
            .AddKurrentDb("Test", options => options.Timeout = 10_000);
        await using var provider = services.BuildServiceProvider();

        var report = await provider
            .GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(cancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        return report.Entries["Test"];
    }

    /// <summary>
    /// Answers the gRPC calls in memory. Reading <c>$all</c> is denied, any other stream does not exist.
    /// </summary>
    private sealed class RestrictedServerHandler(bool denyStreamReads) : HttpMessageHandler
    {
        private const string Ok = "0";
        private const string PermissionDenied = "7";
        private const string Unimplemented = "12";

        // gRPC frame header (5 bytes), followed by `ReadResp { stream_not_found = 4 {} }`
        private static readonly byte[] _streamNotFound = [0, 0, 0, 0, 2, 0x22, 0];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (
                request.Content is null
                || request.RequestUri?.AbsolutePath.EndsWith(".Streams/Read", StringComparison.Ordinal) != true
            )
            {
                return CreateResponse(request, Unimplemented);
            }

            var message = await request.Content.ReadAsByteArrayAsync(cancellationToken);

            return denyStreamReads || IsReadAll(message)
                ? CreateResponse(request, PermissionDenied)
                : CreateResponse(request, Ok, _streamNotFound);
        }

        // Frame header (5 bytes), tag of `ReadReq.options`, its length as varint, then the first field of the options:
        // 1 is a single stream, 2 is `$all`.
        private static bool IsReadAll(byte[] message)
        {
            var index = 6;
            while ((message[index] & 0x80) != 0)
            {
                index++;
            }

            return (message[index + 1] >> 3) == 2;
        }

        private static HttpResponseMessage CreateResponse(
            HttpRequestMessage request,
            string grpcStatus,
            byte[]? body = null
        )
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(body ?? []),
                RequestMessage = request,
                Version = HttpVersion.Version20,
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");

            // Without a body the status is part of the headers, otherwise it follows as trailer.
            var statusHeaders = body is null ? response.Headers : response.TrailingHeaders;
            statusHeaders.Add("grpc-status", grpcStatus);

            return response;
        }
    }
}
