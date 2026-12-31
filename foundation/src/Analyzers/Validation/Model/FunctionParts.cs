using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Members;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     Lets a function validator name the members another generator of LaunchPad writes (<see cref="GeneratedParts" />): without them neither those
///     names nor the rules after them bind.
/// </summary>
/// <remarks>The copy of the compilation that has them is only asked for when a function looks for something in one of their types that isn't there.</remarks>
internal static class FunctionParts
{
    /// <summary>The model to read a function with: the one given, or one of the compilation with those parts where the function needs them.</summary>
    public static SemanticModel Complete(MethodDeclarationSyntax function, SemanticModel model, CancellationToken cancellationToken) =>
        NamesAGeneratedMember(function, model, cancellationToken)
            ? GeneratedParts.Complete(model.Compilation, cancellationToken).GetSemanticModel(function.SyntaxTree)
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
                if (GeneratedParts.AddTo(target) || GeneratedParts.AddTo(other)) return true;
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
            if (GeneratedParts.AddTo(receiver)) return true;
        }

        return false;
    }
}
