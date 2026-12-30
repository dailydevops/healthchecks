namespace NetEvolve.HealthChecks.Tests.Unit.ArangoDb;

#pragma warning disable CA2025 // test code

using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.ArangoDb;

[TestGroup(nameof(ArangoDb))]
public sealed class ArangoDbAuthenticationTests
{
    [Test]
    [Timeout(15_000)]
    public async Task CheckHealthAsync_WhenPasswordIsEmpty_SendsBasicAuthentication(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var services = new ServiceCollection();
        _ = services.AddLogging().AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        _ = services
            .AddHealthChecks()
            .AddArangoDb("Test", options =>
            {
                options.Mode = ArangoDbClientCreationMode.Internal;
                options.TransportAddress = $"http://127.0.0.1:{port}";
                options.Username = "root";
                options.Password = string.Empty;
                options.Timeout = 5_000;
            });
        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        var authorizationTask = ReadAuthorizationHeaderAsync(listener, cancellationToken);
        _ = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync(cancellationToken);
        var authorization = await authorizationTask;

        // Assert
        var expected = $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("root:"))}";
        _ = await Assert.That(authorization).IsEqualTo(expected);
    }

    private static async Task<string?> ReadAuthorizationHeaderAsync(
        TcpListener listener,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string headerName = "Authorization:";
        string? authorization = null;

        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);

        while (await reader.ReadLineAsync(cancellationToken) is { Length: > 0 } line)
        {
            if (line.StartsWith(headerName, StringComparison.OrdinalIgnoreCase))
            {
                authorization = line[headerName.Length..].Trim();
            }
        }

        // Only the request matters, the result of the health check is not evaluated.
        await stream.WriteAsync(
            "HTTP/1.1 401 Unauthorized\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(),
            cancellationToken
        );

        return authorization;
    }
}
