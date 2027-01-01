using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing.EntityFramework;

/// <summary>
///     Fixes LPAD5001 by calling <c>modelBuilder.AddLaunchPadEvents()</c> for an outbox and <c>AddLaunchPadInbox()</c> for an inbox in the DbContext's <c>OnModelCreating</c>, which it writes where the DbContext has none. Offered only in a library, whose factory can't apply the joints of an application. A DbContext in another assembly is
///     not fixed.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AddOutboxToModelCodeFix))]
[Shared]
public sealed class AddOutboxToModelCodeFix : CodeFixProvider
{
    private const string OnModelCreating = DesignTimeFactoryReader.OnModelCreating;

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DesignTimeFactoryAnalyzer.FactoryWithoutJoints.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var project = context.Document.Project;
        var compilation = await project.GetCompilationAsync(context.CancellationToken).ConfigureAwait(false);
        foreach (var diagnostic in context.Diagnostics)
        {
            if (!diagnostic.Properties.TryGetValue(DesignTimeFactoryAnalyzer.DbContextProperty, out var name) || name is null) continue;
            if (!diagnostic.Properties.TryGetValue(DesignTimeFactoryAnalyzer.AddTablesProperty, out var value) || !Enum.TryParse(value, false, out EventTables tables) || tables is EventTables.None) continue;
            if (compilation?.GetTypeByMetadataName(name) is not { } type) continue;

            // The OnModelCreating the DbContext has, or a declaration that can take one; a generated file is no document of the project.
            var method = type.GetMembers(OnModelCreating).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsOverride);
            var target = ( method?.DeclaringSyntaxReferences ?? type.DeclaringSyntaxReferences ).FirstOrDefault(r => project.GetDocument(r.SyntaxTree) is { });
            if (target is null) continue;
            var document = project.GetDocument(target.SyntaxTree)!;
            var declaration = await target.GetSyntaxAsync(context.CancellationToken).ConfigureAwait(false);
            context.RegisterCodeFix(CodeAction.Create($"Add {DesignTimeFactoryReader.Describe(tables)} to the model of the DbContext", ct => FixAsync(document, declaration, tables, ct), $"{nameof(AddOutboxToModelCodeFix)}:{name}"), diagnostic);
        }
    }

    private static async Task<Document> FixAsync(Document document, SyntaxNode declaration, EventTables tables, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        SyntaxNode? updated = declaration switch
        {
            MethodDeclarationSyntax method => AddCall(method, DesignTimeFactoryReader.AddTables(tables)),
            ClassDeclarationSyntax type => AddMethod(type, DesignTimeFactoryReader.AddTables(tables)),
            _ => null,
        };
        if (root is null || model is null || updated is null) return document;

        var imported = model.GetImportScopes(declaration.SpanStart, cancellationToken).SelectMany(scope => scope.Imports).Select(i => i.NamespaceOrType.ToDisplayString()).ToArray();
        root = root.ReplaceNode(declaration, updated.WithAdditionalAnnotations(Formatter.Annotation));
        foreach (var (table, name) in new[] { (EventTables.Inbox, EventNames.InboxNamespace), (EventTables.Outbox, EventNames.OutboxNamespace) })
        {
            if (!tables.HasFlag(table) || imported.Contains(name)) continue;
            var generator = SyntaxGenerator.GetGenerator(document);
            root = generator.AddNamespaceImports(root, generator.NamespaceImportDeclaration(name));
        }

        return document.WithSyntaxRoot(root);
    }

    private static StatementSyntax Call(string modelBuilder, string addTables) => Statement($"{modelBuilder}.{addTables};");

    // On a line of its own, whose ending the formatter makes the document's.
    private static StatementSyntax Statement(string text) => SyntaxFactory.ParseStatement(text).WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed);

    // First, so that what the application says about the tables stays below it.
    private static MethodDeclarationSyntax? AddCall(MethodDeclarationSyntax method, string addTables)
    {
        if (method.ParameterList.Parameters is not [var parameter]) return null;
        var call = Call(parameter.Identifier.Text, addTables);
        if (method.Body is { } body)
        {
            var index = body.Statements.FirstOrDefault() is ExpressionStatementSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax, Name.Identifier.Text: OnModelCreating } } } ? 1 : 0;
            return method.WithBody(body.WithStatements(body.Statements.Insert(index, call)));
        }

        return method.ExpressionBody is not { } expression
            ? null
            : method.WithExpressionBody(null)
                    .WithSemicolonToken(default)
                    .WithBody(SyntaxFactory.Block(call, SyntaxFactory.ExpressionStatement(expression.Expression.WithoutTrivia())))
                    .WithTrailingTrivia(method.GetTrailingTrivia());
    }

    private static ClassDeclarationSyntax AddMethod(ClassDeclarationSyntax type, string addTables)
    {
        var method = SyntaxFactory.MethodDeclaration(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword)), OnModelCreating)
                                  .AddModifiers(SyntaxFactory.Token(SyntaxKind.ProtectedKeyword), SyntaxFactory.Token(SyntaxKind.OverrideKeyword))
                                  .AddParameterListParameters(
                                       SyntaxFactory.Parameter(SyntaxFactory.Identifier("modelBuilder"))
                                                    .WithType(SyntaxFactory.ParseTypeName("global::Microsoft.EntityFrameworkCore.ModelBuilder").WithAdditionalAnnotations(Simplifier.Annotation))
                                   )
                                  .WithBody(SyntaxFactory.Block(Statement($"base.{OnModelCreating}(modelBuilder);"), Call("modelBuilder", addTables)));
        if (!type.SemicolonToken.IsKind(SyntaxKind.SemicolonToken)) return type.AddMembers(method);

        // class LaunchContext(...) : DbContext(...); has no braces to put it in.
        var trailing = type.SemicolonToken.TrailingTrivia;
        return type.WithSemicolonToken(default)
                   .WithOpenBraceToken(SyntaxFactory.Token(SyntaxKind.OpenBraceToken))
                   .WithCloseBraceToken(SyntaxFactory.Token(SyntaxKind.CloseBraceToken).WithTrailingTrivia(trailing))
                   .AddMembers(method);
    }
}
