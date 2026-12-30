namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NetEvolve.HealthChecks.Dapr;
using NetEvolve.HealthChecks.SqlServer;

public sealed class MarkerAttributeReferenceTests
{
    [Test]
    public async Task PackageAssemblies_DoNotReferenceUnpublishedAttributeAssembly()
    {
        // Arrange
        // Together, both packages use all three marker attributes.
        Assembly[] assemblies = [typeof(DaprOptions).Assembly, typeof(SqlServerOptions).Assembly];

        // Act
        var affected = assemblies
            .Where(a =>
                a.GetReferencedAssemblies()
                    .Any(r => string.Equals(r.Name, "SourceGenerator.Attributes", StringComparison.Ordinal))
            )
            .Select(a => a.GetName().Name);

        // Assert
        _ = await Assert.That(string.Join(", ", affected)).IsEqualTo(string.Empty);
    }
}
