using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     Adds the <c>Unauthorized</c> and <c>Forbidden</c> cases a response lacks (LPAD6002) to its <c>union</c> declaration, where that is in the
///     solution. A union written by hand, and a response that is no union, are the application's to change.
/// </summary>
/// <remarks>There is no fix all: a new case changes what everyone who reads the response has to handle.</remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RefusalCasesCodeFix))]
[Shared]
public sealed class RefusalCasesCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [AuthorizationDiagnostics.RefusalWithoutCase.Id];

    /// <inheritdoc />
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            if (diagnostic.Location.SourceTree?.FilePath is { } path && path != root.SyntaxTree.FilePath) continue;
            if (root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration) continue;
            if (model.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol request || Requests.AnsweredOnce(request) is not { } response) continue;
            if (RefusalCases.Read(response) is not { } cases) continue;

            // With one case, a declaration isn't read as a union (RefusalCases), so there is nothing to add to it either.
            foreach (var reference in cases.Union.DeclaringSyntaxReferences)
            {
                if (await reference.GetSyntaxAsync(context.CancellationToken).ConfigureAwait(false) is not UnionDeclarationSyntax { ParameterList: { } } union) continue;
                if (context.Document.Project.Solution.GetDocument(union.SyntaxTree) is not { } document) continue;
                string[] missing = [.. new[] { cases.Unauthorized is null ? AccessStatements.Unauthorized : null, cases.Forbidden is null ? AccessStatements.Forbidden : null }.OfType<string>()];
                var title = $"Add {string.Join(" and ", missing.Select(name => name[( name.LastIndexOf('.') + 1 )..]))} to {union.Identifier.ValueText}";
                context.RegisterCodeFix(CodeAction.Create(title, cancellationToken => AddAsync(document, union, missing, cancellationToken), nameof(RefusalCasesCodeFix)), diagnostic);
                break;
            }
        }
    }

    private static async Task<Document> AddAsync(Document document, UnionDeclarationSyntax union, string[] missing, CancellationToken cancellationToken)
    {
        if (await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is not { } root) return document;
        // Parsed as a union's own list: a case has no name, which a parameter anywhere else must have.
        var parsed = (UnionDeclarationSyntax)SyntaxFactory.ParseMemberDeclaration($"union U({string.Join(", ", missing.Select(name => "global::" + name))});")!;
        var added = parsed.ParameterList!.Parameters.Select(parameter => parameter.WithType(parameter.Type!.WithAdditionalAnnotations(Simplifier.Annotation)));
        var list = union.ParameterList!;
        return document.WithSyntaxRoot(root.ReplaceNode(list, list.WithParameters(list.Parameters.AddRange(added)).WithAdditionalAnnotations(Formatter.Annotation)));
    }
}
