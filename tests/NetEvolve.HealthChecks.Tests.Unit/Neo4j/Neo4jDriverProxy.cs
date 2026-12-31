namespace NetEvolve.HealthChecks.Tests.Unit.Neo4j;

using System;
using System.Reflection;
using System.Threading.Tasks;
using global::Neo4j.Driver;

/// <summary>
/// Stands in for the driver, its session and its result cursor, and records the configuration of the opened session.
/// </summary>
public class Neo4jDriverProxy : DispatchProxy
{
    public SessionConfig? SessionConfig { get; private set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        targetMethod?.Name switch
        {
            "AsyncSession" => OpenSession(args is [Action<SessionConfigBuilder> configure] ? configure : null),
            "RunAsync" => Task.FromResult(Create<IResultCursor, Neo4jDriverProxy>()),
            "get_IsOpen" => true,
            "DisposeAsync" => ValueTask.CompletedTask,
            _ => null,
        };

    private IAsyncSession OpenSession(Action<SessionConfigBuilder>? configure)
    {
        // The driver offers no public constructor for these types.
        SessionConfig = (SessionConfig)Activator.CreateInstance(typeof(SessionConfig), nonPublic: true)!;
        var builder = (SessionConfigBuilder)
            Activator.CreateInstance(
                typeof(SessionConfigBuilder),
                BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null,
                args: [SessionConfig],
                culture: null
            )!;
        configure?.Invoke(builder);

        return Create<IAsyncSession, Neo4jDriverProxy>();
    }
}
