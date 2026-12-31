using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Members;

namespace Generators.Core.Tests;

/// <summary>
///     What a generator that reads a type of the application is told that LaunchPad's other generators add to it, which it can't see itself, against
///     what they do add. A generator that adds properties to such a type and isn't in <c>GeneratedParts</c> fails this, where one of the cases of
///     <see cref="GeneratorCachingTests" /> has such a type.
/// </summary>
public class GeneratedPartsTests
{
    // The analyzers are compiled against a class that these tests don't see.
    private static readonly Func<Compilation, CancellationToken, Compilation> Complete = typeof(InheritFromGenerator)
       .Assembly.GetType("Rocket.Surgery.LaunchPad.Analyzers.Members.GeneratedParts", true)!
       .GetMethod("Complete")!
       .CreateDelegate<Func<Compilation, CancellationToken, Compilation>>();

    public static IEnumerable<GeneratorCachingTests.Case> Cases() => GeneratorCachingTests.Table.Where(z => z.Generator.Assembly == typeof(InheritFromGenerator).Assembly);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Know_Each_Property_A_Generator_Adds(GeneratorCachingTests.Case @case)
    {
        // A generator sees the attributes, which are written first.
        var source = Write(typeof(AttributesGenerator));
        var written = Write(@case.Generator);

        var declared = Properties(source).ToHashSet();
        var added = Properties(written).Where(z => !declared.Contains(z)).Where(z => source.GetTypeByMetadataName(z.Type) is { }).ToArray();
        var known = Properties(Complete(source, CancellationToken.None)).ToHashSet();

        await added.Where(z => !known.Contains(z)).Select(z => z.ToString()).Should().BeEmpty();
        // Or the case would say nothing about them.
        if (@case.Generator.Namespace == typeof(InheritFromGenerator).Namespace) await added.Should().NotBeEmpty();

        Compilation Write(Type generator)
        {
            var (driver, compilation) = GeneratorCachingTests.Run(generator, @case.Source, @case.Others);
            _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
            return output;
        }
    }

    private static IEnumerable<(string Type, string Property, string Is, string Attributes)> Properties(Compilation compilation) =>
        from type in compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>()
        from property in type.GetMembers().OfType<IPropertySymbol>()
        where property is { DeclaredAccessibility: Accessibility.Public, IsImplicitlyDeclared: false }
        select (Name(type), property.Name, property.Type.ToDisplayString(), string.Join(' ', property.GetAttributes().Select(a => a.ToString()).Order(StringComparer.Ordinal)));

    private static string Name(INamedTypeSymbol type) => type.ContainingType is { } containing
        ? $"{Name(containing)}+{type.MetadataName}"
        : type.ContainingNamespace is { IsGlobalNamespace: false } ns ? $"{ns.ToDisplayString()}.{type.MetadataName}" : type.MetadataName;
}
