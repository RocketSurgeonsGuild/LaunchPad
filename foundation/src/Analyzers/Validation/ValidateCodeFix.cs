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

/// <summary>Fixes LPAD3002: adds <c>[Validate]</c> to the type whose members carry rules.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ValidateCodeFix))]
[Shared]
public sealed class ValidateCodeFix : CodeFixProvider
{
    private const string Title = "Add [Validate]";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Diagnostics.ValidateMissing.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            if (root.FindToken(diagnostic.Location.SourceSpan.Start).Parent?.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } type) continue;
            context.RegisterCodeFix(CodeAction.Create(Title, ct => AddAsync(context.Document, type, ct), Title), diagnostic);
        }
    }

    private static async Task<Document> AddAsync(Document document, TypeDeclarationSyntax type, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null) return document;

        // The full name, which the simplifier shortens where the namespace is imported.
        var name = SyntaxFactory.ParseName("global::" + ValidationSymbols.RulesNamespace + ".Validate").WithAdditionalAnnotations(Simplifier.Annotation);
        var list = SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Attribute(name)));
        var leading = type.GetLeadingTrivia();
        var indentation = leading.Count > 0 && leading[^1].IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(leading[^1]) : SyntaxFactory.TriviaList();
        var endOfLine = root.DescendantTrivia().FirstOrDefault(static z => z.IsKind(SyntaxKind.EndOfLineTrivia)) is { RawKind: not 0 } found
            ? found
            : SyntaxFactory.LineFeed;

        // The attribute goes last, on a line of its own: the type's comments and other attributes stay above it.
        var updated = type.AttributeLists.Count > 0
            ? type.WithAttributeLists(type.AttributeLists.Add(list.WithLeadingTrivia(indentation).WithTrailingTrivia(endOfLine)))
            : type.WithLeadingTrivia(indentation).WithAttributeLists(SyntaxFactory.SingletonList(list.WithLeadingTrivia(leading).WithTrailingTrivia(endOfLine)));
        return document.WithSyntaxRoot(root.ReplaceNode(type, updated));
    }
}
