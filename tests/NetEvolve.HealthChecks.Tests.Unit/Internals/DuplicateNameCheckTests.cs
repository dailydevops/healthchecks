namespace NetEvolve.HealthChecks.Tests.Unit.Internals;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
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
    public async Task Add_WhenNameIsUsedByOtherType_ThrowsArgumentException()
    {
        // Arrange
        var isFactoryInvoked = false;
        var builder = new ServiceCollection()
            .AddHealthChecks()
            .Add(
                new HealthCheckRegistration(
                    "Test",
                    _ =>
                    {
                        isFactoryInvoked = true;
                        return IHealthCheck.Mock();
                    },
                    null,
                    null
                )
            );

        // Act
        void Act() => builder.AddSQLite("test");

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
        _ = await Assert.That(isFactoryInvoked).IsFalse();
    }

    [Test]
    public async Task Add_ManyChecks_RunsEarlierConfigurationOnce()
    {
        // Arrange
        var calls = 0;
        var builder = new ServiceCollection().AddHealthChecks();
        _ = builder.Services.Configure<HealthCheckServiceOptions>(_ => calls++);

        // Act
        for (var i = 0; i < 100; i++)
        {
            _ = builder.AddSQLite($"check-{i}");
        }

        // Assert
        _ = await Assert.That(calls).IsEqualTo(1);
    }

    [Test]
    public async Task Add_ManyChecks_AllocationsScaleLinearly()
    {
        // Arrange
        _ = RegistrationBytes(50); // warm-up

        // Act
        var small = RegistrationBytes(200);
        var large = RegistrationBytes(400);

        // Assert
        _ = await Assert.That((double)large / small).IsLessThan(3);
    }

    [Test]
    public void Add_WhenPlainCheckIsAddedBetween_ThrowsArgumentException()
    {
        // Arrange
        var builder = new ServiceCollection().AddHealthChecks().AddSQLite("First");
        _ = builder.AddCheck("Plain", () => HealthCheckResult.Healthy());

        // Act
        void Act() => builder.AddSQLite("plain");

        // Assert
        _ = Assert.Throws<ArgumentException>("name", Act);
    }

    [Test]
    public async Task Add_WhenEarlierConfigurationWasRemoved_AcceptsTheNameAgain()
    {
        // Arrange
        var builder = new ServiceCollection().AddHealthChecks().AddSQLite("First");
        _ = builder.Services.RemoveAll<IConfigureOptions<HealthCheckServiceOptions>>();

        // Act
        void Act() => builder.AddSQLite("First");

        // Assert
        _ = await Assert.That(Act).ThrowsNothing();
    }

    private static long RegistrationBytes(int count)
    {
        var builder = new ServiceCollection().AddHealthChecks();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < count; i++)
        {
            _ = builder.AddSQLite($"check-{i}");
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
