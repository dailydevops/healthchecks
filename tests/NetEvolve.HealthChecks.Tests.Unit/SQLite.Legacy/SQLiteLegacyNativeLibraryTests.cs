namespace NetEvolve.HealthChecks.Tests.Unit.SQLite.Legacy;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[TestGroup($"{nameof(SQLite)}.{nameof(Legacy)}")]
public sealed class SQLiteLegacyNativeLibraryTests
{
    private const string PackageName = "NetEvolve.HealthChecks.SQLite.Legacy";

    /// <summary>
    /// The test output always contains the native library, because other packages bring it along. Therefore only the
    /// dependencies of the package itself are followed.
    /// </summary>
    [Test]
    public async Task Dependencies_OfSqliteLegacyPackage_ShouldContainNativeSqliteLibrary(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var manifestPath = Path.Combine(AppContext.BaseDirectory, "NetEvolve.HealthChecks.Tests.Unit.deps.json");
        await using var stream = File.OpenRead(manifestPath);
        using var manifest = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var targetName = manifest.RootElement.GetProperty("runtimeTarget").GetProperty("name").GetString()!;
        var libraries = manifest
            .RootElement.GetProperty("targets")
            .GetProperty(targetName)
            .EnumerateObject()
            .ToDictionary(x => x.Name.Split('/')[0], x => x.Value, StringComparer.OrdinalIgnoreCase);

        // Act
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nativePackages = new List<string>();
        var pending = new Queue<string>();
        pending.Enqueue(PackageName);
        while (pending.TryDequeue(out var name))
        {
            if (!visited.Add(name) || !libraries.TryGetValue(name, out var library))
            {
                continue;
            }

            var content = library.GetRawText();
            if (
                content.Contains("/native/", StringComparison.Ordinal)
                && content.Contains("e_sqlite3", StringComparison.Ordinal)
            )
            {
                nativePackages.Add(name);
            }

            if (library.TryGetProperty("dependencies", out var dependencies))
            {
                foreach (var dependency in dependencies.EnumerateObject())
                {
                    pending.Enqueue(dependency.Name);
                }
            }
        }

        // Assert
        using (Assert.Multiple())
        {
            _ = await Assert.That(visited.Contains("System.Data.SQLite")).IsTrue();
            _ = await Assert.That(nativePackages).IsNotEmpty();
        }
    }
}
