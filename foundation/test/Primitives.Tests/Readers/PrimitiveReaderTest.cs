using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Rocket.Surgery.LaunchPad.Generation;
using Rocket.Surgery.LaunchPad.Primitives;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>Asks one of the parts that read a domain primitive, without a generator, what it reads of the one type of a source.</summary>
public abstract class PrimitiveReaderTest
{
    private static readonly CSharpParseOptions Options = new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER", "LAUNCHPAD_PRIMITIVES_NODATIME"]);
    private static readonly Lazy<CSharpCompilation> WithNodaTime = new(() => Compile(true));
    private static readonly Lazy<CSharpCompilation> WithoutNodaTime = new(() => Compile(false));

    private static CSharpCompilation Compile(bool nodaTime) => CSharpCompilation.Create(
        "Application",
        [CSharpSyntaxTree.ParseText(Attributes(), Options)],
        [
            .. ReferenceAssemblies.Net,
            ReferenceAssemblies.Of(typeof(PrimitiveError).Assembly.Location),
            .. nodaTime ? [ReferenceAssemblies.Of(typeof(NodaTime.Instant).Assembly.Location)] : Array.Empty<MetadataReference>(),
        ],
        new(OutputKind.DynamicallyLinkedLibrary)
    );

    // What the generator writes into every project.
    private static string Attributes()
    {
        using var reader = new StreamReader(typeof(DomainPrimitiveGenerator).Assembly.GetManifestResourceStream("Rocket.Surgery.LaunchPad.Primitives.Sources.PrimitiveAttributes.cs")!);
        return reader.ReadToEnd();
    }

    /// <summary>The type of a source that has a primitive attribute, and what is reported while it is read. No generator completes the source, so it needn't compile.</summary>
    internal static Declared Declare(string source, bool nodaTime = true)
    {
        var tree = CSharpSyntaxTree.ParseText("#nullable enable\nusing System;\nusing System.Text.RegularExpressions;\nusing Rocket.Surgery.LaunchPad.Primitives;\nnamespace Sample;\n" + source, Options);
        var compilation = ( nodaTime ? WithNodaTime : WithoutNodaTime ).Value.AddSyntaxTrees(tree);
        var model = compilation.GetSemanticModel(tree);
        var (syntax, type, attribute) = tree
                                       .GetRoot()
                                       .DescendantNodes()
                                       .OfType<TypeDeclarationSyntax>()
                                       .Select(z => (Syntax: z, Type: model.GetDeclaredSymbol(z)!))
                                       .Select(static z => (z.Syntax, z.Type, Attribute: z.Type.GetAttributes().FirstOrDefault(static a => PrimitiveReader.IsPrimitiveAttribute(a.AttributeClass))))
                                       .First(static z => z.Attribute is { });
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        return new(new(type, attribute!, PrimitiveKinds.ShapeOf(PrimitiveReader.KindOf(attribute!.AttributeClass!))!.Value, Location.None, compilation, diagnostics), syntax, diagnostics);
    }

    internal sealed record Declared(DeclaredPrimitive Primitive, TypeDeclarationSyntax Syntax, ImmutableArray<DiagnosticInfo>.Builder Diagnostics)
    {
        /// <summary>The ID and message of each problem, in order.</summary>
        public string[] Messages => Describe(Diagnostics);
    }

    internal static string[] Describe(IEnumerable<DiagnosticInfo> diagnostics) =>
        [.. diagnostics.Select(static z => z.ToDiagnostic()).Select(static z => z.Id + ": " + z.GetMessage(CultureInfo.InvariantCulture))];
}
