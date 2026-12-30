namespace NetEvolve.HealthChecks.Tests.Unit.Sftp;

using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using NetEvolve.Extensions.TUnit;
using NetEvolve.HealthChecks.Sftp;
using TUnit.Mocks;

[TestGroup(nameof(Sftp))]
public sealed class SftpPrivateKeyTests
{
    private const string TestName = "Sftp";

    [Test]
    public async Task GetPrivateKeyAsync_WhenFileOrPassphraseChanges_ShouldDecryptAgain(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var keyPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pem");
        var passphrase = Guid.NewGuid().ToString("N");
        var options = new SftpOptions { PrivateKeyPath = keyPath, PrivateKeyPassphrase = passphrase };
        using var healthCheck = new SftpHealthCheck(IServiceProvider.Mock(), IOptionsMonitor<SftpOptions>.Mock());

        try
        {
            // Act
            await WriteKeyAsync(keyPath, passphrase, cancellationToken);
            var writtenAt = File.GetLastWriteTimeUtc(keyPath);
            var first = await healthCheck.GetPrivateKeyAsync(TestName, options, cancellationToken);
            var unchanged = await healthCheck.GetPrivateKeyAsync(TestName, options, cancellationToken);

            // A replaced key is found even if the time stamp stays the same, like for a link to another file.
            await WriteKeyAsync(keyPath, passphrase, cancellationToken);
            File.SetLastWriteTimeUtc(keyPath, writtenAt);
            var replaced = await healthCheck.GetPrivateKeyAsync(TestName, options, cancellationToken);

            options.PrivateKeyPassphrase = "invalid";
            async Task ActWithWrongPassphrase() =>
                _ = await healthCheck.GetPrivateKeyAsync(TestName, options, cancellationToken);

            // Assert
            using (Assert.Multiple())
            {
                _ = await Assert.That(unchanged).IsSameReferenceAs(first);
                _ = await Assert.That(replaced).IsNotSameReferenceAs(first);
                _ = await Assert.That(ActWithWrongPassphrase).Throws<Exception>();
            }
        }
        finally
        {
            File.Delete(keyPath);
        }
    }

    private static async Task WriteKeyAsync(string path, string passphrase, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var rsa = RSA.Create(2048);
        var parameters = new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1_000);
        await File.WriteAllTextAsync(
            path,
            rsa.ExportEncryptedPkcs8PrivateKeyPem(passphrase, parameters),
            cancellationToken
        );
    }
}
