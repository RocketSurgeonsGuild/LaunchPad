using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Fixes LPAD4035 by making the options of the design-time factory with a <c>JointDbContextOptionsBuilder</c>, which applies the
///     application's joints. Offered where the project has that type, which a library doesn't, and the factory makes a
///     <c>DbContextOptionsBuilder</c> where the arguments of <c>CreateDbContext</c> are at hand.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ApplyJointsInFactoryCodeFix))]
[Shared]
public sealed class ApplyJointsInFactoryCodeFix : CodeFixProvider
{
    private const string Title = "Apply the application's joints in the design-time factory";
    private const string OptionsBuilder = "Microsoft.EntityFrameworkCore.DbContextOptionsBuilder";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [EventDiagnostics.FactoryLeavesOutTheOutbox.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model?.Compilation.GetTypeByMetadataName($"{DesignTimeFactoryReader.JointBuilderNamespace}.{DesignTimeFactoryReader.JointBuilder}`1") is null) return;

        foreach (var diagnostic in context.Diagnostics)
        {
            // On an event host when the factory is in a library.
            if (root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } factory) continue;
            var creation = factory.DescendantNodes()
                                  .OfType<BaseObjectCreationExpressionSyntax>()
                                  .FirstOrDefault(c => c is { ArgumentList: null or { Arguments.Count: 0 }, Initializer: null } && model.GetTypeInfo(c, context.CancellationToken).Type is { } type && IsOptionsBuilder(type));
            var parameter = creation?.FirstAncestorOrSelf<MethodDeclarationSyntax>()?.ParameterList.Parameters
                                     .FirstOrDefault(p => p.Type is { } type && model.GetTypeInfo(type, context.CancellationToken).Type is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String });
            if (creation is null || parameter is null) continue;

            // DbContextOptionsBuilder without a type argument says nothing of the DbContext, which the factory makes one of.
            var dbContext = ( model.GetTypeInfo(creation, context.CancellationToken).Type as INamedTypeSymbol )?.TypeArguments.FirstOrDefault()
             ?? ( model.GetDeclaredSymbol(factory, context.CancellationToken) is { } symbol ? DesignTimeFactoryReader.Contexts(symbol, model.Compilation).FirstOrDefault() : null );
            if (dbContext is null) continue;
            var expression = $"new {DesignTimeFactoryReader.JointBuilder}<{dbContext.ToMinimalDisplayString(model, creation.SpanStart)}>({parameter.Identifier.Text})";
            context.RegisterCodeFix(CodeAction.Create(Title, ct => FixAsync(context.Document, creation, expression, ct), nameof(ApplyJointsInFactoryCodeFix)), diagnostic);
        }
    }

    private static bool IsOptionsBuilder(ITypeSymbol type) =>
        $"{type.ContainingNamespace?.ToDisplayString()}.{type.Name}" == OptionsBuilder;

    private static async Task<Document> FixAsync(Document document, BaseObjectCreationExpressionSyntax creation, string expression, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || model is null) return document;

        var imported = model.GetImportScopes(creation.SpanStart, cancellationToken)
                            .Any(scope => scope.Imports.Any(i => i.NamespaceOrType.ToDisplayString() == DesignTimeFactoryReader.JointBuilderNamespace));
        root = root.ReplaceNode(creation, SyntaxFactory.ParseExpression(expression).WithTriviaFrom(creation).WithAdditionalAnnotations(Formatter.Annotation));
        if (!imported)
        {
            var generator = SyntaxGenerator.GetGenerator(document);
            root = generator.AddNamespaceImports(root, generator.NamespaceImportDeclaration(DesignTimeFactoryReader.JointBuilderNamespace));
        }

        return document.WithSyntaxRoot(root);
    }
}
