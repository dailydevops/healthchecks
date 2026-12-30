namespace NetEvolve.HealthChecks.Tests.Integration.DB2;

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using IBM.Data.Db2;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Db2;

public sealed class DB2Database : IAsyncInitializer, IAsyncDisposable
{
    private readonly Db2Container _database = new Db2Builder(
        /*dockerimage*/"icr.io/db2_community/db2:12.1.6.0"
    )
        .WithLogger(NullLogger.Instance)
        .WithAcceptLicenseAgreement(true)
        .Build();

    public string ConnectionString => _database.GetConnectionString();

    public async ValueTask DisposeAsync() => await _database.DisposeAsync().ConfigureAwait(false);

    public async Task InitializeAsync()
    {
        await _database.StartAsync().ConfigureAwait(false);

        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        // The native DB2 driver needs libxml2.so.2, which Ubuntu 26.04 no longer provides. The database image contains it.
        // Once it is loaded, the dynamic linker uses it for the driver as well.
        // The resolver replaces LD_LIBRARY_PATH, which has to be set before the process starts.
        const string containerPath = "/tmp/libxml2.so.2";
        var result = await _database
            .ExecAsync(["cp", "--dereference", "/usr/lib64/libxml2.so.2", containerPath])
            .ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Unable to copy libxml2.so.2: {result.Stderr}");
        }

        var library = await _database.ReadFileAsync(containerPath).ConfigureAwait(false);
        var libraryPath = Path.Combine(AppContext.BaseDirectory, "libxml2.so.2");
        await File.WriteAllBytesAsync(libraryPath, library).ConfigureAwait(false);
        _ = NativeLibrary.Load(libraryPath);

        var driverDirectory = Path.Combine(AppContext.BaseDirectory, "clidriver", "lib");
        NativeLibrary.SetDllImportResolver(typeof(DB2Connection).Assembly, (name, _, _) =>
            NativeLibrary.TryLoad(Path.Combine(driverDirectory, name), out var handle) ? handle : 0
        );
    }
}
