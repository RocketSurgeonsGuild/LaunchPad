using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

using Rocket.Surgery.LaunchPad.Primitives.Analyzers;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Analyzers;

namespace Primitives.Tests.Analyzers;

/// <summary>LPAD2027: domain primitives where <c>LaunchPadEnablePrimitives</c> is <c>false</c>, in the project and in an application's libraries.</summary>
public class FeatureAnalyzerTests
{
    private const string Off = "LAUNCHPAD_NO_PRIMITIVES";
    private const string Source = "using Rocket.Surgery.LaunchPad.Primitives; namespace Sample; [StrongId<System.Guid>] public sealed partial record OrderId; [StringPrimitive, MaxLength(10)] public sealed partial record Code;";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Report_A_Domain_Primitive()
    {
        var diagnostics = await Analyze(Project(Source, OutputKind.DynamicallyLinkedLibrary, Off));

        await diagnostics.Select(static z => z.Id).Should().BeEquivalentTo(["LPAD2027", "LPAD2027"]);
        await diagnostics.Select(static z => z.Location.SourceTree!.GetText().ToString(z.Location.SourceSpan)).Should().BeEquivalentTo(["OrderId", "Code"]);
        await diagnostics[0].Severity.Should().BeEqualTo(DiagnosticSeverity.Error);
    }

    [Test]
    public async Task Should_Report_Nothing_Without_The_Switch_Or_A_Domain_Primitive()
    {
        await ( await Analyze(Project(Source, OutputKind.DynamicallyLinkedLibrary)) ).Should().BeEmpty();
        await ( await Analyze(Project("namespace Sample; [System.Serializable] public class Plain;", OutputKind.DynamicallyLinkedLibrary, Off)) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Report_A_Library_With_Domain_Primitives_In_An_Application()
    {
        using var file = new MemoryStream();
        var emitted = Generate(Project(Source, OutputKind.DynamicallyLinkedLibrary)).Emit(file, cancellationToken: Cancellation);
        await emitted.Diagnostics.Where(static z => z.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var library = MetadataReference.CreateFromImage(ImmutableArray.Create(file.ToArray()));

        var diagnostic = ( await Analyze(Project("return;", OutputKind.ConsoleApplication, Off).AddReferences(library)) ).Single();

        await diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().BeEqualTo(
            "Sample has domain primitives (Sample.Code, Sample.OrderId), and LaunchPadEnablePrimitives is false in this application, so none of its libraries learns how to read and write them; remove the setting"
        );
        await ( await Analyze(Project("return;", OutputKind.ConsoleApplication).AddReferences(library)) ).Should().BeEmpty();
        await ( await Analyze(Project("public class A;", OutputKind.DynamicallyLinkedLibrary, Off).AddReferences(library)) ).Should().BeEmpty();
    }

    private static CSharpCompilation Project(string source, OutputKind kind, params string[] symbols) =>
        CSharpCompilation.Create(
            kind == OutputKind.ConsoleApplication ? "Application" : "Sample",
            [CSharpSyntaxTree.ParseText(source, new(LanguageVersion.Preview, preprocessorSymbols: symbols), "Source.cs")],
            [.. ReferenceAssemblies.Net, ReferenceAssemblies.Of(typeof(Rocket.Surgery.LaunchPad.Primitives.PrimitiveError).Assembly.Location)],
            new(kind, nullableContextOptions: NullableContextOptions.Enable)
        );

    private static Compilation Generate(CSharpCompilation compilation)
    {
        _ = CSharpGeneratorDriver.Create([new DomainPrimitiveGenerator().AsSourceGenerator()], parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options)
                                 .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _, Cancellation);
        return updated;
    }

    private static async Task<ImmutableArray<Diagnostic>> Analyze(CSharpCompilation compilation) =>
        await Generate(compilation).WithAnalyzers([new FeatureAnalyzer()]).GetAnalyzerDiagnosticsAsync(Cancellation);
}
