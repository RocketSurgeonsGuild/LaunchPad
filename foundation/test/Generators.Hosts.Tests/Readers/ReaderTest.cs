using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Generation;

namespace Generators.Hosts.Tests.Readers;

/// <summary>
///     Asks one of the readers of an operation, without a generator, what it reads of the one host of a source.
/// </summary>
public abstract class ReaderTest() : GeneratorTest()
{
    // The source of a case is C# that compiles, but for what it names.
    private static readonly Lazy<CSharpCompilation> Empty = new(
        () => CSharpCompilation.Create(
            "Server",
            [Parse(AttributeSources)],
            [.. ReferenceAssemblies.AspNetCore, .. MediatorAssemblies.Append(typeof(Rocket.Surgery.LaunchPad.Foundation.NotFound).Assembly).Select(assembly => ReferenceAssemblies.Of(assembly.Location))],
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        )
    );

    private static SyntaxTree Parse(string source) => CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]));

    /// <summary>A library the project of a host references, as the compiler reads it from its assembly.</summary>
    internal static MetadataReference Library(string name, string source, params MetadataReference[] references)
    {
        using var assembly = new MemoryStream();
        var result = Empty.Value.WithAssemblyName(name).AddReferences(references).AddSyntaxTrees(Parse("using Keryx;\nusing Rocket.Surgery.LaunchPad.Api;\nusing Rocket.Surgery.LaunchPad.Foundation;\n" + source)).Emit(assembly);
        return result.Success
            ? MetadataReference.CreateFromImage(assembly.ToArray())
            : throw new InvalidOperationException(string.Join('\n', result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
    }

    /// <summary>The host of a source, as the reader of a transport gets it.</summary>
    internal static HostContext Host(HostKind kind, string source, params string[] expectedErrors) => Host(kind, source, [], expectedErrors);

    internal static HostContext Host(HostKind kind, string source, MetadataReference[] references, params string[] expectedErrors)
    {
        // With what LaunchPad's other generators write, as the pipeline of a host reads it.
        var compilation = GeneratedParts.Complete(
            Empty.Value.AddReferences(references).AddSyntaxTrees(
                Parse(
                    $"""
                    using Keryx;
                    using Rocket.Surgery.LaunchPad.Api;
                    using Rocket.Surgery.LaunchPad.Foundation;

                    namespace Server;

                    public sealed record RocketModel(System.Guid Id, string Name);

                    {source}
                    """
                )
            ),
            CancellationToken.None
        );
        string[] errors = [.. compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).Where(d => !expectedErrors.Any(d.Contains))];
        return errors.Length > 0
            ? throw new InvalidOperationException(string.Join('\n', errors))
            : new(compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>().Single(type => type.GetAttributes().Any(a => a.AttributeClass?.Name == "OperationAttribute")), kind, compilation, ImmutableDictionary<string, DocumentationEntry>.Empty);
    }

    /// <summary>The first operation of a host.</summary>
    internal static OperationContext Operation(HostContext host)
    {
        var entry = host.Entries[0];
        return new(host, (INamedTypeSymbol)entry.AttributeClass!.TypeArguments[0], entry, LocationInfo.None);
    }

    internal static OperationContext Operation(HostKind kind, string source, params string[] expectedErrors) => Operation(Host(kind, source, expectedErrors));

    /// <summary>The IDs of what was reported, in order.</summary>
    internal static string Reported(HostContext host) => string.Join(' ', host.Diagnostics.Select(d => d.Descriptor.Id));

    internal static string Reported(OperationContext operation) => Reported(operation.Host);
}
