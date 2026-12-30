using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     Fixes LPAD3001 either way: <c>[ValidateNested]</c> to validate the member with its type's validator, or <c>[SkipValidation]</c> to say
///     that leaving it out is deliberate.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NestedValidationCodeFix))]
[Shared]
public sealed class NestedValidationCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Diagnostics.NestedValidationNotDecided.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindToken(diagnostic.Location.SourceSpan.Start).Parent;
            SyntaxNode? target = node?.FirstAncestorOrSelf<ParameterSyntax>();
            target ??= node?.FirstAncestorOrSelf<MemberDeclarationSyntax>(static z => z is PropertyDeclarationSyntax or FieldDeclarationSyntax);
            if (target is null) continue;
            foreach (var attribute in new[] { "ValidateNested", "SkipValidation", })
            {
                var title = "Add [" + attribute + "]";
                context.RegisterCodeFix(CodeAction.Create(title, ct => AddAsync(context.Document, target, attribute, ct), title), diagnostic);
            }
        }
    }

    private static async Task<Document> AddAsync(Document document, SyntaxNode target, string attribute, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null) return document;

        // The full name, which the simplifier shortens where the namespace is imported.
        var name = SyntaxFactory.ParseName("global::" + ValidationSymbols.RulesNamespace + "." + attribute).WithAdditionalAnnotations(Simplifier.Annotation);
        var list = SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Attribute(name)));
        SyntaxNode updated;
        switch (target)
        {
            case ParameterSyntax parameter:
                updated = parameter
                         .WithoutLeadingTrivia()
                         .WithAttributeLists(parameter.AttributeLists.Add(list.WithTrailingTrivia(SyntaxFactory.Space)))
                         .WithLeadingTrivia(parameter.GetLeadingTrivia());
                break;
            case MemberDeclarationSyntax member:
                var leading = member.GetLeadingTrivia();
                var indentation = leading.Count > 0 && leading[^1].IsKind(SyntaxKind.WhitespaceTrivia)
                    ? SyntaxFactory.TriviaList(leading[^1])
                    : SyntaxFactory.TriviaList();
                var endOfLine = root.DescendantTrivia().FirstOrDefault(static z => z.IsKind(SyntaxKind.EndOfLineTrivia)) is { RawKind: not 0 } found
                    ? found
                    : SyntaxFactory.LineFeed;
                // The attribute goes last, on a line of its own: the member's comments and other attributes stay above it.
                updated = member.AttributeLists.Count > 0
                    ? member.WithAttributeLists(member.AttributeLists.Add(list.WithLeadingTrivia(indentation).WithTrailingTrivia(endOfLine)))
                    : member.WithLeadingTrivia(indentation).WithAttributeLists(SyntaxFactory.SingletonList(list.WithLeadingTrivia(leading).WithTrailingTrivia(endOfLine)));
                break;
            default:
                return document;
        }

        return document.WithSyntaxRoot(root.ReplaceNode(target, updated));
    }
}
