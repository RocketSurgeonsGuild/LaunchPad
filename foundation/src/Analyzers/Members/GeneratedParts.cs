using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     The members LaunchPad's generators add to the types of an application, for a generator that reads such a type. One generator can't see what
///     another writes, so in the compilation it is given those members don't exist, with their attributes, types and what they hide.
/// </summary>
/// <remarks>
///     <para>
///         The parts are the text those generators write themselves, added to a copy of the compilation that everybody who needs it shares. So
///         nobody works out for themselves which members a type gets.
///     </para>
///     <para>
///         A generator that adds properties to a type of the application goes in <see cref="PartsOf" /> and <see cref="AddTo" />, which
///         <c>GeneratedPartsTests</c> compares with what every generator writes.
///     </para>
/// </remarks>
internal static class GeneratedParts
{
    private static readonly ConditionalWeakTable<Compilation, Compilation> Completed = new();

    // By tree, which an edit elsewhere leaves as it is: only the edited file is searched again.
    private static readonly ConditionalWeakTable<SyntaxTree, TypeDeclarationSyntax[]> Candidates = new();

    // Whether a type gets a part, which only the declarations of the project say. What is in it can be more: [InheritFrom] copies code.
    private static readonly ReadDeclarations<bool> HasParts = new();

    /// <summary>The compilation with those parts, or itself where no type gets one.</summary>
    /// <param name="compilation">The compilation a generator is given.</param>
    /// <param name="cancellationToken">The token of the generator.</param>
    public static Compilation Complete(Compilation compilation, CancellationToken cancellationToken) =>
        Completed.GetValue(compilation, z => AddParts(z, cancellationToken));

    /// <summary>Whether a type, or a base class it has members from, is one of those generators'.</summary>
    /// <param name="type">The type.</param>
    public static bool AddTo(ITypeSymbol? type)
    {
        for (var current = Underlying(type); current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            if (current.MayHave("InheritFrom", "Mutable") && current.GetAttributes().Any(static z => InheritFromMembers.IsInheritFrom(z) || MutableMembers.IsMutable(z))) return true;
            if (current.Interfaces.Any(static z => TrackingInterfaces.IsPropertyTracking(z) || TrackingInterfaces.IsOptionalTracking(z))) return true;
            if (IdempotencyKeyMember.NeedsKey(current)) return true;
        }

        return false;
    }

    private static INamedTypeSymbol? Underlying(ITypeSymbol? type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var argument] } ? argument as INamedTypeSymbol : type as INamedTypeSymbol;

    private static IEnumerable<string> PartsOf(INamedTypeSymbol type, Compilation compilation, CancellationToken cancellationToken) =>
    [
        .. InheritFromGenerator.PartsOf(type, compilation),
        .. PropertyTrackingGenerator.PartsOf(type, compilation, cancellationToken),
        .. GraphqlOptionalPropertyTrackingGenerator.PartsOf(type, compilation, cancellationToken),
        .. MutableGenerator.PartOf(type, compilation, cancellationToken) is { } part ? [part] : Array.Empty<string>(),
        .. IdempotentRequestGenerator.KeyPartOf(type) is { } key ? [key] : Array.Empty<string>(),
    ];

    private static Compilation AddParts(Compilation compilation, CancellationToken cancellationToken)
    {
        var parts = new List<SyntaxTree>();
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var declarations = Declarations.Of(compilation);
        foreach (var tree in compilation.SyntaxTrees)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidates = Candidates.GetValue(tree, static z => FindCandidates(z));
            if (candidates.Length == 0) continue;
            var model = compilation.GetSemanticModel(tree);
            foreach (var candidate in candidates)
            {
                var isKnown = HasParts.TryGet(candidate, declarations, out var hasParts);
                if (isKnown && !hasParts || model.GetDeclaredSymbol(candidate, cancellationToken) is not { } type) continue;
                if (!isKnown) HasParts.Keep(candidate, declarations, hasParts = AddTo(type));
                if (!hasParts || !seen.Add(type)) continue;
                parts.AddRange(PartsOf(type, compilation, cancellationToken).Select(text => CSharpSyntaxTree.ParseText(text, (CSharpParseOptions)tree.Options, cancellationToken: cancellationToken)));
            }
        }

        return parts.Count == 0 ? compilation : compilation.AddSyntaxTrees(parts);
    }

    // The types with an attribute or a base list, which may have one of theirs.
    private static TypeDeclarationSyntax[] FindCandidates(SyntaxTree tree) =>
        [
            .. tree.GetRoot()
                   .DescendantNodes(static z => z is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax)
                   .OfType<TypeDeclarationSyntax>()
                   .Where(static z => z.AttributeLists.Count > 0 || z.BaseList is { }),
        ];
}
