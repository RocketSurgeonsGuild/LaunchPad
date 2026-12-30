using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Members;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     Lets a function validator name the members <c>[InheritFrom]</c> and <c>[Mutable]</c> write. One generator can't see what another
///     writes, so those members don't exist in the compilation this one reads, and neither they nor the rules after them bind.
/// </summary>
/// <remarks>
///     The parts those generators write are added to a copy of the compilation, which every function that needs it shares. It is only made
///     when a function looks for something in one of their types that isn't there.
/// </remarks>
internal static class GeneratedParts
{
    private static readonly ConditionalWeakTable<Compilation, Compilation> Completed = new();

    // By tree, which an edit elsewhere leaves as it is: only the edited file is searched again.
    private static readonly ConditionalWeakTable<SyntaxTree, TypeDeclarationSyntax[]> Candidates = new();

    /// <summary>The model to read a function with: the one given, or one of the compilation with those parts where the function needs them.</summary>
    public static SemanticModel Complete(MethodDeclarationSyntax function, SemanticModel model, CancellationToken cancellationToken) =>
        NamesAGeneratedMember(function, model, cancellationToken)
            ? Completed.GetValue(model.Compilation, compilation => AddParts(compilation, cancellationToken)).GetSemanticModel(function.SyntaxTree)
            : model;

    // Whether a name of the function is not found in a type that gets a part, or Include compares the members of one.
    private static bool NamesAGeneratedMember(MethodDeclarationSyntax function, SemanticModel model, CancellationToken cancellationToken)
    {
        foreach (var name in function.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            var found = model.GetSymbolInfo(name, cancellationToken);
            if (found.Symbol is IMethodSymbol { Name: "Include", TypeArguments: [var other], ContainingType: { TypeArguments: [var target] } builder }
             && ValidationSymbols.Is(builder, ValidationSymbols.RuntimeNamespace, "IValidationBuilder"))
            {
                if (GetsAPart(target) || GetsAPart(other)) return true;
                continue;
            }

            if (found.Symbol is not null || found.CandidateSymbols.Length > 0) continue;
            var receiver = name.Parent switch
            {
                MemberAccessExpressionSyntax access when access.Name == name => model.GetTypeInfo(access.Expression, cancellationToken).Type,
                MemberBindingExpressionSyntax => name.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>(z => z.WhenNotNull.Span.Contains(name.Span)) is { } conditional
                    ? model.GetTypeInfo(conditional.Expression, cancellationToken).Type
                    : null,
                _ => model.GetDeclaredSymbol(function, cancellationToken)?.ContainingType,
            };
            if (GetsAPart(receiver)) return true;
        }

        return false;
    }

    // Whether the type, or a base class it has members from, is one of those generators'.
    private static bool GetsAPart(ITypeSymbol? type)
    {
        for (var current = type is null ? null : ValidationSymbols.Underlying(type); current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            if (current.GetAttributes().Any(static z => InheritFromMembers.IsInheritFrom(z) || MutableMembers.IsMutable(z))) return true;
        }

        return false;
    }

    private static Compilation AddParts(Compilation compilation, CancellationToken cancellationToken)
    {
        var parts = new List<SyntaxTree>();
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var tree in compilation.SyntaxTrees)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidates = Candidates.GetValue(tree, static z => FindCandidates(z));
            if (candidates.Length == 0) continue;
            var model = compilation.GetSemanticModel(tree);
            foreach (var candidate in candidates)
            {
                if (model.GetDeclaredSymbol(candidate, cancellationToken) is not INamedTypeSymbol type || !seen.Add(type)) continue;
                foreach (var text in InheritFromGenerator.PartsOf(type, compilation)) Add(text, tree);
                if (MutableGenerator.PartOf(type, compilation, cancellationToken) is { } part) Add(part, tree);
            }
        }

        return compilation.AddSyntaxTrees(parts);

        void Add(string text, SyntaxTree source) => parts.Add(CSharpSyntaxTree.ParseText(text, (CSharpParseOptions)source.Options, cancellationToken: cancellationToken));
    }

    // The types with an attribute, which may be one of those.
    private static TypeDeclarationSyntax[] FindCandidates(SyntaxTree tree) =>
        [
            .. tree.GetRoot()
                   .DescendantNodes(static z => z is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax)
                   .OfType<TypeDeclarationSyntax>()
                   .Where(static z => z.AttributeLists.Count > 0),
        ];
}
