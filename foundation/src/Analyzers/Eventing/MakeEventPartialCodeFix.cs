using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>Makes an event and the types it is nested in <c>partial</c>, as LPAD4013 asks for.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeEventPartialCodeFix))]
[Shared]
public sealed class MakeEventPartialCodeFix : CodeFixProvider
{
    private const string Title = "Make the event partial";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [EventDiagnostics.EventMustBePartial.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => EveryEventFixer.Instance;

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            context.RegisterCodeFix(CodeAction.Create(Title, ct => FixAsync(context.Document, [diagnostic], ct), Title), diagnostic);
        }

        return Task.CompletedTask;
    }

    private static async Task<Document> FixAsync(Document document, ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken)
    {
        if (await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is not { } root) return document;

        var declarations = diagnostics.SelectMany(diagnostic => root.FindNode(diagnostic.Location.SourceSpan).AncestorsAndSelf().OfType<TypeDeclarationSyntax>())
                                      .Where(static declaration => !declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
                                      .Distinct();
        return document.WithSyntaxRoot(root.ReplaceNodes(declarations, static (_, declaration) => AddPartial(declaration)));
    }

    // It is the last modifier, so what stands before the keyword of a type without modifiers comes before it.
    private static TypeDeclarationSyntax AddPartial(TypeDeclarationSyntax declaration)
    {
        var partial = SyntaxFactory.Token(SyntaxKind.PartialKeyword).WithTrailingTrivia(SyntaxFactory.Space);
        return declaration.Modifiers.Count > 0
            ? declaration.WithModifiers(declaration.Modifiers.Add(partial))
            : declaration.WithModifiers([partial.WithLeadingTrivia(declaration.Keyword.LeadingTrivia)]).WithKeyword(declaration.Keyword.WithLeadingTrivia());
    }

    // Events nested in one type each want it to be partial, which merging their fixes would say more than once.
    private sealed class EveryEventFixer : DocumentBasedFixAllProvider
    {
        public static readonly EveryEventFixer Instance = new();

        protected override async Task<Document?> FixAllAsync(FixAllContext fixAllContext, Document document, ImmutableArray<Diagnostic> diagnostics) =>
            await FixAsync(document, diagnostics, fixAllContext.CancellationToken).ConfigureAwait(false);
    }
}
