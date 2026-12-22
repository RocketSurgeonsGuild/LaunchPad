using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Events;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.CodeFixes;

/// <summary>Adds the <c>partial</c> (and, for Minimal API and event hosts, <c>static</c>) modifiers that LPAD1010 and LPAD4001 ask for.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeHostPartialCodeFix))]
[Shared]
public sealed class MakeHostPartialCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [ApiDiagnostics.HostMustBePartial.Id, EventDiagnostics.HostMustBeStaticPartial.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        foreach (var diagnostic in context.Diagnostics)
        {
            // Only a diagnostic in this document: its span means nothing in another one.
            if (diagnostic.Location.SourceTree?.FilePath is { } path && root?.SyntaxTree.FilePath is { } here && path != here) continue;
            if (root?.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { Parent: not ClassDeclarationSyntax } declaration) continue;
            var makeStatic = diagnostic.Properties.TryGetValue("static", out var value) && value == "true";
            var host = diagnostic.Id == EventDiagnostics.HostMustBeStaticPartial.Id ? "event host" : "operation host";
            var title = makeStatic ? $"Make the {host} static partial" : $"Make the {host} partial";
            context.RegisterCodeFix(
                CodeAction.Create(title, ct => Fix(context.Document, declaration, makeStatic, ct), title),
                diagnostic
            );
        }
    }

    private static async Task<Document> Fix(Document document, ClassDeclarationSyntax declaration, bool makeStatic, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null) return document;

        var modifiers = declaration.Modifiers;
        // Modifier order: accessibility, static, partial.
        if (makeStatic && !modifiers.Any(SyntaxKind.StaticKeyword))
        {
            var index = modifiers.IndexOf(SyntaxKind.PartialKeyword);
            modifiers = modifiers.Insert(index >= 0 ? index : modifiers.Count, SyntaxFactory.Token(SyntaxKind.StaticKeyword));
        }

        if (!modifiers.Any(SyntaxKind.PartialKeyword)) modifiers = modifiers.Add(SyntaxFactory.Token(SyntaxKind.PartialKeyword));

        var updated = declaration.Modifiers.Count == 0
            ? declaration.WithModifiers(modifiers.Replace(modifiers[0], modifiers[0].WithLeadingTrivia(declaration.Keyword.LeadingTrivia))).WithKeyword(declaration.Keyword.WithLeadingTrivia(SyntaxFactory.Space))
            : declaration.WithModifiers(SyntaxFactory.TokenList(modifiers.Select((m, i) => i == 0 ? m.WithLeadingTrivia(declaration.Modifiers[0].LeadingTrivia) : m.WithLeadingTrivia().WithTrailingTrivia(SyntaxFactory.Space)).Select((m, i) => i == 0 ? m.WithTrailingTrivia(SyntaxFactory.Space) : m)));
        return document.WithSyntaxRoot(root.ReplaceNode(declaration, updated));
    }
}
