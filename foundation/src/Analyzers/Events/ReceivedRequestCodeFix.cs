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
    public override FixAllProvider GetFixAllProvider() => EveryRequestFixer.Instance;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            if (Read(model, root, diagnostic, [], context.CancellationToken) is not { } missing) continue;
            context.RegisterCodeFix(
                CodeAction.Create(
                    $"Add the request of {missing.Event.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}",
                    _ => Task.FromResult(context.Document.WithSyntaxRoot(root.InsertNodesAfter(missing.Host, [Request(missing)]))),
                    nameof(ReceivedRequestCodeFix)
                ),
                diagnostic
            );
        }
    }

    /// <summary>A request to write after its event host.</summary>
    private sealed record Missing(ClassDeclarationSyntax Host, TypeSyntax EventSyntax, INamedTypeSymbol Event, string Name);

    private static Missing? Read(SemanticModel model, SyntaxNode root, Diagnostic diagnostic, HashSet<string> taken, CancellationToken cancellationToken)
    {
        // Only a diagnostic in this document: its span means nothing in another one.
        if (diagnostic.Location.SourceTree?.FilePath is { } path && path != root.SyntaxTree.FilePath) return null;
        if (root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<AttributeSyntax>() is not { } listing) return null;
        if (listing.DescendantNodes().OfType<TypeArgumentListSyntax>().FirstOrDefault()?.Arguments is not [{ } eventSyntax]) return null;
        return  listing.FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } host 
            ?   null  
            :  model.GetTypeInfo(eventSyntax, cancellationToken).Type is INamedTypeSymbol type
            ? new(host, eventSyntax, type, UnusedName(model, host.SpanStart, $"On{EventHostReader.DefaultName(type)}", taken))
            : null ;
    }

    private static MemberDeclarationSyntax Request(Missing missing)
    {
        var type = missing.EventSyntax.WithoutTrivia().ToString();
        // A public request can't have an event that is not public.
        var accessibility = IsPublic(missing.Event) ? "public" : "internal";
        // Inside of a record of the same name, the event's would mean the record.
        var record = missing.EventSyntax.DescendantTokens().Any(static t => t.Text is "Message") ? "ReceivedMessage" : "Message";
        // The document's own: the formatter doesn't replace the one after the request.
        var found = missing.Host.SyntaxTree.GetRoot().DescendantTrivia().FirstOrDefault(static z => z.IsKind(SyntaxKind.EndOfLineTrivia));
        var endOfLine = SyntaxFactory.ElasticEndOfLine(found.IsKind(SyntaxKind.EndOfLineTrivia) ? found.ToString() : "\n");
        var request = SyntaxFactory.ParseMemberDeclaration(
                                        $$"""
                                        {{accessibility}} static partial class {{missing.Name}}
                                        {
                                            public sealed record {{record}}({{type}} Event) : global::{{EventNames.Namespace}}.Received<{{type}}>(Event);
                                        }
                                        """
                                    )!
                                   .WithLeadingTrivia(endOfLine, endOfLine)
                                   .WithTrailingTrivia(endOfLine)
                                   .WithAdditionalAnnotations(Formatter.Annotation, Simplifier.Annotation);
        return request.ReplaceNodes(request.DescendantNodes().OfType<QualifiedNameSyntax>(), static (_, node) => node.WithAdditionalAnnotations(Simplifier.Annotation));
    }

    private static string UnusedName(SemanticModel model, int position, string name, HashSet<string> taken)
    {
        var unused = name;
        for (var number = 2; taken.Contains(unused) || !model.LookupNamespacesAndTypes(position, name: unused).IsEmpty; number++) unused = name + number;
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

    /// <summary>
    ///     Fix all: one request for each event of a project. Every event host that receives the event is reported, and one request is enough for
    ///     all of them.
    /// </summary>
    private sealed class EveryRequestFixer : FixAllProvider
    {
        public static EveryRequestFixer Instance { get; } = new();

        public override IEnumerable<FixAllScope> GetSupportedFixAllScopes() => FixAllDiagnostics.Scopes;

        public override async Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
        {
            var diagnostics = await FixAllDiagnostics.OfAsync(fixAllContext).ConfigureAwait(false);
            var solution = fixAllContext.Solution;
            var projects = diagnostics.Select(z => (Diagnostic: z, Document: solution.GetDocument(z.Location.SourceTree)))
                                      .Where(static z => z.Document is { })
                                      .OrderBy(static z => z.Document!.FilePath, StringComparer.Ordinal)
                                      .ThenBy(static z => z.Diagnostic.Location.SourceSpan.Start)
                                      .GroupBy(static z => z.Document!.Project.Id)
                                      .ToArray();
            return projects.Length == 0 ? null : CodeAction.Create("Add the missing requests", Apply, nameof(ReceivedRequestCodeFix));

            async Task<Solution> Apply(CancellationToken cancellationToken)
            {
                var updated = solution;
                foreach (var project in projects)
                {
                    var events = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
                    var names = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var document in project.GroupBy(static z => z.Document!.Id, static z => z.Diagnostic))
                    {
                        var root = await solution.GetDocument(document.Key)!.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
                        var model = await solution.GetDocument(document.Key)!.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
                        if (root is null || model is null) continue;
                        var requests = new List<Missing>();
                        foreach (var diagnostic in document)
                        {
                            if (Read(model, root, diagnostic, names, cancellationToken) is not { } missing || !events.Add(missing.Event)) continue;
                            names.Add(missing.Name);
                            requests.Add(missing);
                        }

                        root = root.TrackNodes(requests.Select(static z => z.Host).Distinct());
                        foreach (var host in requests.GroupBy(static z => z.Host)) root = root.InsertNodesAfter(root.GetCurrentNode(host.Key)!, host.Select(Request));
                        updated = updated.WithDocumentSyntaxRoot(document.Key, root);
                    }
                }

                return updated;
            }
        }
    }
}
