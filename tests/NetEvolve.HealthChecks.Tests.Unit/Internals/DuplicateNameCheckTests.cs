namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetEvolve.HealthChecks.SQLite;

public sealed class DuplicateNameCheckTests
{
    [Test]
    public async Task Add_WhenNameIsUnique_DoesNotBuildServiceProvider()
    {
        // Arrange
        var services = new ServiceCollection();
        // An open generic service with a closed implementation lets `BuildServiceProvider` throw.
        _ = ServiceCollectionDescriptorExtensions.Add(
            services,
            ServiceDescriptor.Singleton(typeof(IList<>), typeof(List<string>))
        );
        var builder = services.AddHealthChecks();

        // Act
        void Act() => builder.AddSQLite("First").AddSQLite("Second");

        // Assert
        _ = await Assert.That(Act).ThrowsNothing();
        _ = Assert.Throws<ArgumentException>(() => services.BuildServiceProvider());
    }

    [Test]
    public async Task Add_WhenNameIsUsedByOtherType_DisposesServiceProvider()
    {
        // Arrange
        var isDisposed = false;
        var services = new ServiceCollection();
        _ = services.AddSingleton(_ => new DisposeCallback(() => isDisposed = true));
        var builder = services
            .AddHealthChecks()
            .Add(
                new HealthCheckRegistration(
                    "Test",
                    provider =>
                    {
                        _ = provider.GetRequiredService<DisposeCallback>();
                        return IHealthCheck.Mock();
                    },
                    null,
                    null
                )
            );

        // Act
        _ = builder.AddSQLite("test");

        // Assert
        _ = await Assert.That(isDisposed).IsTrue();
    }

    private sealed class DisposeCallback(Action callback) : IDisposable
    {
        public void Dispose() => callback();
    }
}
