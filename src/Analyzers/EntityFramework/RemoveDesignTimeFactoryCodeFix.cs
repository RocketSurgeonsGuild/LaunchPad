using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;

namespace Rocket.Surgery.LaunchPad.Analyzers.EntityFramework;

/// <summary>
///     Fixes LPAD5001 by removing the design-time factory, and its file when nothing else is in it. Offered only where the analyzer saw that
///     Entity Framework Core's tools get the same DbContext from the application (<see cref="DesignTimeFactoryRemoval" />), and nothing in the
///     solution uses the factory. A title of its own says when they then use another database.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(RemoveDesignTimeFactoryCodeFix))]
[ExtensionOrder(Before = nameof(ApplyJointsInFactoryCodeFix))]
[Shared]
public sealed class RemoveDesignTimeFactoryCodeFix : CodeFixProvider
{
    private const string Title = "Remove the factory";
    private const string ApplicationDatabaseTitle = "Remove the factory (dotnet ef then uses the application's database)";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DesignTimeFactoryAnalyzer.FactoryWithoutJoints.Id];

    /// <summary>None: it deletes code, so someone decides about each factory, and <c>dotnet format</c> never does.</summary>
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            if (!diagnostic.Properties.TryGetValue(DesignTimeFactoryAnalyzer.RemovalProperty, out var removal)) continue;
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (root?.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<ClassDeclarationSyntax>() is not { } factory
             || model?.GetDeclaredSymbol(factory, context.CancellationToken) is not { } symbol)
            {
                continue;
            }

            var references = await SymbolFinder.FindReferencesAsync(symbol, context.Document.Project.Solution, context.CancellationToken).ConfigureAwait(false);
            if (references.Any(r => r.Locations.Any())) continue;
            var title = removal == DesignTimeFactoryRemoval.SameDatabase ? Title : ApplicationDatabaseTitle;
            context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(Remove(context.Document, root, factory)), nameof(RemoveDesignTimeFactoryCodeFix)), diagnostic);
        }
    }

    private static Solution Remove(Document document, SyntaxNode root, ClassDeclarationSyntax factory)
    {
        var solution = document.Project.Solution;
        return root is CompilationUnitSyntax unit && IsAlone(unit, factory)
            ? solution.RemoveDocument(document.Id)
            : root.RemoveNode(factory, SyntaxRemoveOptions.KeepUnbalancedDirectives) is { } updated ? solution.WithDocumentSyntaxRoot(document.Id, updated) : solution;
    }

    private static bool IsAlone(CompilationUnitSyntax unit, ClassDeclarationSyntax factory)
    {
        return  unit is not { AttributeLists.Count: 0, Members: [var member] } || unit.Usings.Any(u => u.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)) 
            ?  false 
            :  member == factory || ( member is BaseNamespaceDeclarationSyntax { Members: [var only] } && only == factory );
    }
}
