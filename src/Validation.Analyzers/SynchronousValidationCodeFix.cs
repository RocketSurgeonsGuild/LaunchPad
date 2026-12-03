using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers;

/// <summary>
///     Fixes LPAD3002: <c>IValidate&lt;T&gt;</c> becomes <c>IValidateAsync&lt;T&gt;</c>, and in the same document each call of its
///     <c>Validate</c> becomes an awaited <c>ValidateAsync</c>, with the cancellation token of the method it is in if that has one. The method
///     becomes asynchronous if it isn't.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SynchronousValidationCodeFix))]
[Shared]
public sealed class SynchronousValidationCodeFix : CodeFixProvider
{
    private const string Title = "Validate asynchronously";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Diagnostics.SynchronousUseOfAsyncValidator.Id];

    /// <inheritdoc />
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not GenericNameSyntax name) continue;
            context.RegisterCodeFix(CodeAction.Create(Title, ct => FixAsync(context.Document, name, ct), Title), diagnostic);
        }
    }

    private static async Task<Document> FixAsync(Document document, GenericNameSyntax name, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || model is null || model.GetSymbolInfo(name, cancellationToken).Symbol is not INamedTypeSymbol type) return document;

        // Every mention of this IValidate<T> in the document, and every call of its Validate.
        var names = new HashSet<SyntaxNode>();
        var calls = new Dictionary<SyntaxNode, string?>();
        var functions = new HashSet<SyntaxNode>();
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case GenericNameSyntax { Identifier.ValueText: "IValidate" } other
                    when SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(other, cancellationToken).Symbol, type):
                    names.Add(other);
                    break;
                case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Validate" } } call
                    when model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
                     && SymbolEqualityComparer.Default.Equals(method.ContainingType, type):
                    var function = FunctionOf(call);
                    calls.Add(call, function is null ? null : Token(function, model, cancellationToken));
                    if (function is not null) functions.Add(function);
                    break;
                default:
                    break;
            }
        }

        var rewritten = new Rewriter(names, calls, functions, model, cancellationToken).Visit(root);
        return document.WithSyntaxRoot(rewritten);
    }

    private static SyntaxNode? FunctionOf(SyntaxNode node) =>
        node.Ancestors().FirstOrDefault(static z => z is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax);

    // The cancellation token a function takes, by name.
    private static string? Token(SyntaxNode function, SemanticModel model, CancellationToken cancellationToken)
    {
        var symbol = function is AnonymousFunctionExpressionSyntax
            ? model.GetSymbolInfo(function, cancellationToken).Symbol as IMethodSymbol
            : model.GetDeclaredSymbol(function, cancellationToken) as IMethodSymbol;
        return symbol
             ?.Parameters.FirstOrDefault(static z => z.Type is { Name: "CancellationToken", ContainingNamespace: { Name: "Threading", ContainingNamespace.Name: "System" } })
             ?.Name;
    }

    private sealed class Rewriter(
        HashSet<SyntaxNode> names,
        Dictionary<SyntaxNode, string?> calls,
        HashSet<SyntaxNode> functions,
        SemanticModel model,
        CancellationToken cancellationToken
    ) : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitGenericName(GenericNameSyntax node)
        {
            var visited = (GenericNameSyntax)base.VisitGenericName(node)!;
            return names.Contains(node) ? visited.WithIdentifier(SyntaxFactory.Identifier("IValidateAsync").WithTriviaFrom(visited.Identifier)) : visited;
        }

        public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
        {
            var visited = (InvocationExpressionSyntax)base.VisitInvocationExpression(node)!;
            if (!calls.TryGetValue(node, out var token)) return visited;

            var access = (MemberAccessExpressionSyntax)visited.Expression;
            var arguments = visited.ArgumentList;
            if (token is not null) arguments = arguments.AddArguments(SyntaxFactory.Argument(SyntaxFactory.IdentifierName(token)));
            ExpressionSyntax awaited = SyntaxFactory.AwaitExpression(
                SyntaxFactory.Token(SyntaxKind.AwaitKeyword).WithTrailingTrivia(SyntaxFactory.Space),
                visited.WithExpression(access.WithName(SyntaxFactory.IdentifierName("ValidateAsync"))).WithArgumentList(arguments).WithoutLeadingTrivia()
            );
            // The result of the call is used: validator.Validate(x).IsValid.
            if (node.Parent is MemberAccessExpressionSyntax or ConditionalAccessExpressionSyntax) awaited = SyntaxFactory.ParenthesizedExpression(awaited);
            return awaited.WithLeadingTrivia(visited.GetLeadingTrivia());
        }

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
            return !functions.Contains(node) || visited.Modifiers.Any(SyntaxKind.AsyncKeyword)
                ? visited
                : visited
                  .WithReturnType(Returns(node.ReturnType, visited.ReturnType))
                  .WithModifiers(visited.Modifiers.Add(SyntaxFactory.Token(SyntaxKind.AsyncKeyword).WithTrailingTrivia(SyntaxFactory.Space)));
        }

        public override SyntaxNode? VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
        {
            var visited = (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(node)!;
            return !functions.Contains(node) || visited.Modifiers.Any(SyntaxKind.AsyncKeyword)
                ? visited
                : visited
                  .WithReturnType(Returns(node.ReturnType, visited.ReturnType).WithoutLeadingTrivia())
                  .WithModifiers(visited.Modifiers.Add(SyntaxFactory.Token(SyntaxKind.AsyncKeyword).WithLeadingTrivia(visited.ReturnType.GetLeadingTrivia()).WithTrailingTrivia(SyntaxFactory.Space)));
        }

        public override SyntaxNode? VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node)
        {
            var visited = (ParenthesizedLambdaExpressionSyntax)base.VisitParenthesizedLambdaExpression(node)!;
            return !functions.Contains(node) || visited.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword)
                ? visited
                : visited.WithAsyncKeyword(SyntaxFactory.Token(SyntaxKind.AsyncKeyword).WithTrailingTrivia(SyntaxFactory.Space)).WithLeadingTrivia(visited.GetLeadingTrivia());
        }

        public override SyntaxNode? VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node)
        {
            var visited = (SimpleLambdaExpressionSyntax)base.VisitSimpleLambdaExpression(node)!;
            return !functions.Contains(node) || visited.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword)
                ? visited
                : visited.WithAsyncKeyword(SyntaxFactory.Token(SyntaxKind.AsyncKeyword).WithTrailingTrivia(SyntaxFactory.Space)).WithLeadingTrivia(visited.GetLeadingTrivia());
        }

        // void becomes Task, a task stays as it is, anything else becomes a Task of it.
        private TypeSyntax Returns(TypeSyntax original, TypeSyntax visited)
        {
            var type = model.GetTypeInfo(original, cancellationToken).Type;
            if (type is { Name: "Task" or "ValueTask", ContainingNamespace: { Name: "Tasks", ContainingNamespace.Name: "Threading" } }) return visited;
            var task = type is null or { SpecialType: SpecialType.System_Void }
                ? SyntaxFactory.ParseTypeName("global::System.Threading.Tasks.Task")
                : SyntaxFactory.ParseTypeName("global::System.Threading.Tasks.Task<" + visited.WithoutTrivia() + ">");
            return task.WithAdditionalAnnotations(Simplifier.Annotation).WithTriviaFrom(visited);
        }
    }
}
