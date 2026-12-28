using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Writes the request of a received event that has none (LPAD4036), after the event host: a static partial class with the message in it. The
///     handler is the application's to write, and Keryx reports a request without one.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ReceivedRequestCodeFix))]
[Shared]
public sealed class ReceivedRequestCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [EventDiagnostics.ReceivedRequestNotFound.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            // Only a diagnostic in this document: its span means nothing in another one.
            if (diagnostic.Location.SourceTree?.FilePath is { } path && path != root.SyntaxTree.FilePath) continue;
            if (root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<AttributeSyntax>() is not { } listing) continue;
            if (listing.DescendantNodes().OfType<TypeArgumentListSyntax>().FirstOrDefault()?.Arguments is not [{ } eventSyntax]) continue;
            if (listing.FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } host) continue;
            if (model.GetTypeInfo(eventSyntax, context.CancellationToken).Type is not INamedTypeSymbol type) continue;

            var name = UnusedName(model, host.SpanStart, $"On{EventHostReader.DefaultName(type)}");
            // A public request can't have an event that is not public.
            var accessibility = IsPublic(type) ? "public" : "internal";
            var title = $"Add the request of {type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}";
            context.RegisterCodeFix(
                CodeAction.Create(title, _ => Task.FromResult(Fix(context.Document, root, host, eventSyntax, name, accessibility)), $"{nameof(ReceivedRequestCodeFix)}.{name}"),
                diagnostic
            );
        }
    }

    private static Document Fix(Document document, SyntaxNode root, ClassDeclarationSyntax host, TypeSyntax eventSyntax, string name, string accessibility)
    {
        var type = eventSyntax.WithoutTrivia().ToString();
        // Inside of a record of the same name, the event's would mean the record.
        var record = eventSyntax.DescendantTokens().Any(static t => t.Text is "Message") ? "ReceivedMessage" : "Message";
        var request = SyntaxFactory.ParseMemberDeclaration(
                                        $$"""
                                        {{accessibility}} static partial class {{name}}
                                        {
                                            public sealed record {{record}}({{type}} Event) : global::{{EventNames.Namespace}}.Received<{{type}}>(Event);
                                        }
                                        """
                                    )!
                                   .WithLeadingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed, SyntaxFactory.ElasticCarriageReturnLineFeed)
                                   .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed)
                                   .WithAdditionalAnnotations(Formatter.Annotation, Simplifier.Annotation);
        request = request.ReplaceNodes(request.DescendantNodes().OfType<QualifiedNameSyntax>(), static (_, node) => node.WithAdditionalAnnotations(Simplifier.Annotation));
        return document.WithSyntaxRoot(root.InsertNodesAfter(host, [request]));
    }

    private static string UnusedName(SemanticModel model, int position, string name)
    {
        var unused = name;
        for (var number = 2; !model.LookupNamespacesAndTypes(position, name: unused).IsEmpty; number++) unused = name + number;
        return unused;
    }

    private static bool IsPublic(INamedTypeSymbol type)
    {
        for (var current = type; current is { }; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public) return false;
        }

        return type.TypeArguments.All(a => a is not INamedTypeSymbol named || IsPublic(named));
    }
}
