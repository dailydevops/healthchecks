namespace SourceGenerator.HealthChecks.Generators;

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NetEvolve.CodeBuilder;

[Generator(LanguageNames.CSharp)]
internal sealed class SqlHealthCheckGenerator : IIncrementalGenerator
{
    private const string IsTimelyResponse =
        "var isTimelyResponse = options.Timeout == global::System.Threading.Timeout.Infinite || options.Timeout >= Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var toBeImplemented = context
            .SyntaxProvider.ForAttributeWithMetadataName(
                AttributeName.Namespace + AttributeName.GenerateSqlHealthCheck,
                static (s, _) => IsTargetForGeneration(s),
                static (ctx, _) => GetCandidate(ctx)!
            )
            .Where(c => c is not null);

        context.RegisterSourceOutput(toBeImplemented, static (ctx, candidate) => Generate(ctx, candidate));
    }

    private static void Generate(SourceProductionContext context, Candidate candidate)
    {
        var codeBuilder = CodeGenerator.ConfigurableHealthCheck(candidate, builder =>
            GenerateSqlCode(builder, candidate)
        );

        context.AddSource($"{candidate.Name}.g.cs", SourceText.From(codeBuilder.ToString(), Encoding.UTF8));
    }

    private static void GenerateSqlCode(CSharpCodeBuilder builder, Candidate candidate)
    {
        var connectionType = $"global::{candidate.ConnectionTypeNamespace}.{candidate.ConnectionTypeName}";

        _ = builder
            .Append("private ")
            .AppendIf(candidate.AsyncImplementation, "async ")
            .AppendLine("ValueTask<HealthCheckResult> ExecuteHealthCheckAsync(")
            .Indent()
            .AppendLine("string name,")
            .Indent()
            .AppendLine("HealthStatus failureStatus,")
            .Indent()
            .Append(candidate.OptionsTypeName)
            .AppendLine(" options,")
            .Indent()
            .AppendLine("CancellationToken cancellationToken)");
        using (builder.Scope())
        {
            _ = builder
                .AppendLine("ArgumentNullException.ThrowIfNull(options);")
                .AppendLine()
                // The timeout covers connecting and executing, so the measurement starts before the connection is opened.
                .AppendLine("var startTimestamp = Stopwatch.GetTimestamp();");
            if (candidate.AsyncImplementation)
            {
                // Not every driver limits the wait or observes the token, so the check stops waiting on its own.
                // A response slower than the configured timeout is still degraded, therefore the longer value applies.
                _ = builder
                    .AppendLine("var connectionString = options.ConnectionString!;")
                    .AppendLine("PrepareConnectionString(ref connectionString);")
                    .AppendLine($"var connection = new {connectionType}(connectionString);")
                    .AppendLine("var limit = connection.ConnectionTimeout > 0")
                    .Indent()
                    .AppendLine(
                        "? TimeSpan.FromMilliseconds(Math.Min(Math.Max(connection.ConnectionTimeout * 1000L, options.Timeout), int.MaxValue))"
                    )
                    .Indent()
                    .AppendLine(": global::System.Threading.Timeout.InfiniteTimeSpan;")
                    .AppendLine()
                    .AppendLine(
                        "var execution = Task.Run(() => ExecuteCommandAsync(connection, startTimestamp, name, failureStatus, options, cancellationToken), CancellationToken.None);"
                    )
                    // An abandoned execution usually fails later, nobody else observes that exception.
                    .AppendLine(
                        "_ = execution.ContinueWith(static task => _ = task.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);"
                    )
                    .AppendLine("return await execution.WaitAsync(limit, cancellationToken).ConfigureAwait(false);");
            }
            else
            {
                _ = builder
                    .AppendLine($"using var connection = new {connectionType}(options.ConnectionString);")
                    .AppendLine("connection.Open();")
                    .AppendLine("using var command = connection.CreateCommand();")
                    .AppendLine("#pragma warning disable CA2100 // Review SQL queries for security vulnerabilities")
                    .AppendLine("command.CommandText = options.Command;")
                    .AppendLine("#pragma warning restore CA2100 // Review SQL queries for security vulnerabilities")
                    .AppendLine("_ = command.ExecuteNonQuery();")
                    .AppendLine(IsTimelyResponse)
                    .HealthCheckStateValueTask("isTimelyResponse");
            }
        }

        if (candidate.AsyncImplementation)
        {
            GenerateExecuteCommand(builder, connectionType, candidate);
        }
    }

    private static void GenerateExecuteCommand(CSharpCodeBuilder builder, string connectionType, Candidate candidate)
    {
        _ = builder
            .AppendLine()
            .AppendLine("static partial void PrepareConnectionString(ref string connectionString);")
            .AppendLine()
            // Owns the connection, so disposing a stuck connection does not block the check.
            .Append("private static async Task<HealthCheckResult> ExecuteCommandAsync(")
            .Append(connectionType)
            .Append(" connection, long startTimestamp, string name, HealthStatus failureStatus, ")
            .Append(candidate.OptionsTypeName)
            .AppendLine(" options, CancellationToken cancellationToken)");
        using (builder.Scope())
        using (builder.ScopeLine("await using (connection.ConfigureAwait(false))"))
        {
            _ = builder.AppendLine("await connection.OpenAsync(cancellationToken).ConfigureAwait(false);");

            if (candidate.OpenRunsQuery)
            {
                _ = builder.AppendLine(IsTimelyResponse).AppendLine().HealthCheckState("isTimelyResponse");
                return;
            }

            _ = builder.AppendLine("var command = connection.CreateCommand();");

            using (builder.ScopeLine("await using (command.ConfigureAwait(false))"))
            {
                _ = builder
                    .AppendLine("#pragma warning disable CA2100 // Review SQL queries for security vulnerabilities")
                    .AppendLine("command.CommandText = options.Command;")
                    .AppendLine("#pragma warning restore CA2100 // Review SQL queries for security vulnerabilities")
                    .AppendLine("_ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);")
                    .AppendLine(IsTimelyResponse)
                    .AppendLine()
                    .HealthCheckState("isTimelyResponse");
            }
        }
    }

    private static Candidate? GetCandidate(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetNode is not ClassDeclarationSyntax classDeclaration)
        {
            return null;
        }

        var attributeData = context.Attributes.FirstOrDefault(a =>
            a.AttributeClass!.Name == AttributeName.GenerateSqlHealthCheck
        );
        if (attributeData is null)
        {
            return null;
        }

        return GetCandidateInformation(context.SemanticModel, classDeclaration, attributeData);
    }

    private static Candidate? GetCandidateInformation(
        SemanticModel semanticModel,
        ClassDeclarationSyntax classDeclaration,
        AttributeData attributeData
    )
    {
        if (attributeData.ConstructorArguments.Length != 3)
        {
            return null;
        }

        if (attributeData.ConstructorArguments[0].Value is not ISymbol connectionType)
        {
            return null;
        }

        if (attributeData.ConstructorArguments[1].Value is not ISymbol optionsType)
        {
            return null;
        }

        if (semanticModel.GetDeclaredSymbol(classDeclaration) is not ISymbol classSymbol)
        {
            return null;
        }

        return new Candidate
        {
            AsyncImplementation = attributeData.ConstructorArguments[2].Value is bool value && value,
            OpenRunsQuery = attributeData.NamedArguments.Any(x => x is { Key: "OpenRunsQuery", Value.Value: true }),
            Namespace = classSymbol.ContainingNamespace.ToDisplayString(),
            Name = classDeclaration.Identifier.Text,
            ConnectionTypeName = connectionType.Name,
            ConnectionTypeNamespace = connectionType.ContainingNamespace.ToDisplayString(),
            OptionsTypeName = optionsType.Name,
            OptionsTypeNamespace = optionsType.ContainingNamespace.ToDisplayString(),
        };
    }

    private static bool IsTargetForGeneration(SyntaxNode node) =>
        node is ClassDeclarationSyntax { AttributeLists.Count: > 0 } classNode
        && classNode.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword));

    private sealed record Candidate : ICandidate
    {
        public bool AsyncImplementation { get; set; }
        public bool OpenRunsQuery { get; set; }
        public string Namespace { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? ConnectionTypeName { get; set; }
        public string? ConnectionTypeNamespace { get; set; }
        public string OptionsTypeName { get; internal set; } = default!;
        public string OptionsTypeNamespace { get; internal set; } = default!;
    }
}
