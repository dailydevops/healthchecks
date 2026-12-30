namespace NetEvolve.HealthChecks.Tests.Integration.Sftp;

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Renci.SshNet;
using Renci.SshNet.Security;
using Testcontainers.Sftp;
using TUnit.Core.Interfaces;

public sealed class SftpServer : IAsyncInitializer, IAsyncDisposable
{
    internal const string Username = SftpBuilder.DefaultUsername;
    internal const string Password = SftpBuilder.DefaultPassword;

    private SftpContainer _container = default!;

    public string Host => _container.Hostname;

    public int Port => _container.GetMappedPublicPort(SftpBuilder.SftpPort);

    public string HostKeyFingerprint { get; private set; } = default!;

    public string PrivateKeyPath { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pem");

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync().ConfigureAwait(false);
        File.Delete(PrivateKeyPath);
    }

    public async Task InitializeAsync()
    {
        using var rsa = RSA.Create(2048);
        await File.WriteAllTextAsync(PrivateKeyPath, rsa.ExportRSAPrivateKeyPem()).ConfigureAwait(false);
        using var privateKey = new PrivateKeyFile(PrivateKeyPath);
        var publicKey = ((KeyHostAlgorithm)privateKey.HostKeyAlgorithms.First()).Data;

        _container = new SftpBuilder(
            /*dockerimage*/"atmoz/sftp:alpine"
        )
            .WithLogger(NullLogger.Instance)
            .WithResourceMapping(
                Encoding.UTF8.GetBytes($"ssh-rsa {Convert.ToBase64String(publicKey)} test\n"),
                $"/home/{Username}/.ssh/keys/test.pub"
            )
            .Build();
        await _container.StartAsync().ConfigureAwait(false);

        using var client = new SftpClient(Host, Port, Username, Password);
        client.HostKeyReceived += (_, args) => HostKeyFingerprint = $"SHA256:{args.FingerPrintSHA256}";
        await client.ConnectAsync(default).ConfigureAwait(false);
    }
}
