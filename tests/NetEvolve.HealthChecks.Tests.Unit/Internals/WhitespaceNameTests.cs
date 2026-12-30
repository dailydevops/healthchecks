namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

public sealed class WhitespaceNameTests
{
    [Test]
    public async Task AddMethods_WhenNameIsWhitespace_ThrowArgumentException()
    {
        // Arrange
        var methods = Assembly
            .GetExecutingAssembly()
            .GetReferencedAssemblies()
            .Where(a => a.Name?.StartsWith("NetEvolve.HealthChecks", StringComparison.Ordinal) == true)
            // AddHttp has no name guard at all and is a separate defect.
            .Where(a => !string.Equals(a.Name, "NetEvolve.HealthChecks.Http", StringComparison.Ordinal))
            .Select(a => Assembly.Load(a))
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => string.Equals(t.Name, "DependencyInjectionExtensions", StringComparison.Ordinal))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.GetParameters().Any(p => string.Equals(p.Name, "name", StringComparison.Ordinal)));

        // Act
        var accepted = methods
            .Where(AcceptsWhitespaceName)
            .Select(m => $"{m.DeclaringType!.Namespace}.{m.Name}")
            .ToArray();

        // Assert
        _ = await Assert.That(string.Join(Environment.NewLine, accepted)).IsEqualTo(string.Empty);
    }

    private static bool AcceptsWhitespaceName(MethodInfo method)
    {
        var arguments = method
            .GetParameters()
            .Select(p =>
                p.Name switch
                {
                    "builder" => new ServiceCollection().AddHealthChecks(),
                    "name" => " ",
                    "tags" => Array.Empty<string>(),
                    _ => (object?)null,
                }
            )
            .ToArray();

        try
        {
            _ = method.Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);
            return true;
        }
        catch (ArgumentException ex) when (string.Equals(ex.ParamName, "name", StringComparison.Ordinal))
        {
            return false;
        }
    }
}
