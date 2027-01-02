namespace NetEvolve.HealthChecks.Tests.Integration.SslCertificate;

using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// TLS listeners in the test process. Their certificates are issued by a root that only exists in this class.
/// </summary>
public sealed class TlsEndpoints : IAsyncInitializer, IAsyncDisposable
{
    public static readonly DateTimeOffset ExpiresOn = new(2099, 12, 31, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset ExpiredOn = new(2021, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset _notBefore = new(2020, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly CancellationTokenSource _stop = new();
    private readonly List<IDisposable> _resources = [];
    private X509Certificate2 _root = default!;

    /// <summary>The port of a listener whose certificate is valid until <see cref="ExpiresOn"/>.</summary>
    public int ValidPort { get; private set; }

    /// <summary>The port of a listener whose certificate expired on <see cref="ExpiredOn"/>.</summary>
    public int ExpiredPort { get; private set; }

    /// <summary>A port on which nothing listens.</summary>
    public int ClosedPort { get; private set; }

    /// <summary>
    /// Creates a policy that trusts the root of this class only. Everything else is validated as usual.
    /// </summary>
    public X509ChainPolicy CreateChainPolicy(X509RevocationMode revocationMode = X509RevocationMode.NoCheck)
    {
        var policy = new X509ChainPolicy
        {
            TrustMode = X509ChainTrustMode.CustomRootTrust,
            // The test certificates name no revocation list, so their revocation status cannot be checked.
            RevocationMode = revocationMode,
        };
        _ = policy.CustomTrustStore.Add(_root);
        return policy;
    }

    public Task InitializeAsync()
    {
        using var rootKey = RSA.Create(2048);
        var rootRequest = new CertificateRequest(
            "CN=NetEvolve.HealthChecks Test Root",
            rootKey,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1
        );
        rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        rootRequest.CertificateExtensions.Add(
            new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true)
        );
        _root = rootRequest.CreateSelfSigned(_notBefore, ExpiresOn.AddDays(1));

        ValidPort = Start(CreateServerCertificate(ExpiresOn, 1));
        ExpiredPort = Start(CreateServerCertificate(ExpiredOn, 2));

        using var closed = new TcpListener(IPAddress.Loopback, 0);
        closed.Start();
        ClosedPort = ((IPEndPoint)closed.LocalEndpoint).Port;
        closed.Stop();

        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        foreach (var resource in _resources)
        {
            resource.Dispose();
        }

        _root?.Dispose();
        _stop.Dispose();
    }

    private X509Certificate2 CreateServerCertificate(DateTimeOffset notAfter, byte serialNumber)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var alternativeNames = new SubjectAlternativeNameBuilder();
        alternativeNames.AddDnsName("localhost");
        request.CertificateExtensions.Add(alternativeNames.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));

        using var certificate = request.Create(_root, _notBefore, notAfter, [serialNumber]);
        using var withKey = certificate.CopyWithPrivateKey(key);

        // Windows can only use a key for TLS that comes from a key store, so the certificate is loaded again.
        var loaded = X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pfx), null);
        _resources.Add(loaded);
        return loaded;
    }

    private int Start(X509Certificate2 certificate)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        _resources.Add(listener);
        _ = Task.Run(() => AcceptAsync(listener, certificate, _stop.Token));
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task AcceptAsync(
        TcpListener listener,
        X509Certificate2 certificate,
        CancellationToken cancellationToken
    )
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            _ = Task.Run(() => ServeAsync(client, certificate, cancellationToken), cancellationToken);
        }
    }

    private static async Task ServeAsync(
        TcpClient client,
        X509Certificate2 certificate,
        CancellationToken cancellationToken
    )
    {
        // Only at the shutdown of the fixture, which also closes the listener.
        cancellationToken.ThrowIfCancellationRequested();

        using (client)
        {
            try
            {
                var stream = new SslStream(client.GetStream(), leaveInnerStreamOpen: false);
                await using (stream.ConfigureAwait(false))
                {
                    await stream
                        .AuthenticateAsServerAsync(
                            new SslServerAuthenticationOptions { ServerCertificate = certificate },
                            cancellationToken
                        )
                        .ConfigureAwait(false);

                    // Waits until the client closes the connection.
                    _ = await stream.ReadAsync(new byte[1], cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is IOException or AuthenticationException or OperationCanceledException)
            {
                // A client that rejects the certificate ends the handshake.
            }
        }
    }
}
