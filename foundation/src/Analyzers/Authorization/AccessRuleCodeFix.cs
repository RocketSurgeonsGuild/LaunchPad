using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     Writes <c>[RequireScope("")]</c> on a request without a rule (LPAD6001), which is an error (LPAD6003) until someone names the scope;
///     moves a rule from the class around a request to the request (LPAD6004); gives a patch request the rules of its full request (LPAD6005);
///     and removes the exclusion of the check (LPAD6006).
/// </summary>
/// <remarks>
///     Who may send a request is for a person to decide, one request at a time. There is no fix all, and so <c>dotnet format</c>, which knows no
///     other way to fix anything, applies none of these.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AccessRuleCodeFix))]
[Shared]
public sealed class AccessRuleCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
    [
        AuthorizationDiagnostics.RuleMissing.Id, AuthorizationDiagnostics.RuleNotAsked.Id, AuthorizationDiagnostics.PatchWithoutRules.Id, AuthorizationDiagnostics.CheckExcluded.Id,
    ];

    /// <inheritdoc />
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        if (await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false) is not { } root) return;
        foreach (var diagnostic in context.Diagnostics)
        {
            // Only a diagnostic in this document: its span means nothing in another one.
            if (diagnostic.Location.SourceTree?.FilePath is { } path && path != root.SyntaxTree.FilePath) continue;
            var node = root.FindNode(diagnostic.Location.SourceSpan);
            var type = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
            var attribute = node.FirstAncestorOrSelf<AttributeSyntax>();
            if (diagnostic.Id == AuthorizationDiagnostics.RuleMissing.Id && type is { })
            {
                Register("Add [RequireScope] and name the scope", () => root.ReplaceNode(type, WithRules(root, type, [Rule($"global::{AccessStatements.RequireScope[..^"Attribute".Length]}(\"\")")])));
            }
            else if (diagnostic.Id == AuthorizationDiagnostics.PatchWithoutRules.Id && type is { } && diagnostic.Properties.TryGetValue(AuthorizationAnalyzer.RulesProperty, out var rules))
            {
                Register("Add the missing access rules", () => root.ReplaceNode(type, WithRules(root, type, rules!.Split('\n').Select(Rule))));
            }
            else if (diagnostic.Id == AuthorizationDiagnostics.RuleNotAsked.Id
                  && attribute is { }
                  && diagnostic.Properties.TryGetValue(AuthorizationAnalyzer.RequestProperty, out var name)
                  // Another part of the class may hold the request.
                  && type?.Members.OfType<TypeDeclarationSyntax>().FirstOrDefault(member => member.Identifier.ValueText == name) is { } request)
            {
                Register($"Move the access rule to {name}", () => Move(root, attribute, request));
            }
            else if (diagnostic.Id == AuthorizationDiagnostics.CheckExcluded.Id && attribute is { })
            {
                Register("Remove the exclusion", () => Remove(root, attribute));
            }

            void Register(string title, Func<SyntaxNode?> fix) =>
                context.RegisterCodeFix(
                    CodeAction.Create(title, _ => Task.FromResult(fix() is { } updated ? context.Document.WithSyntaxRoot(updated) : context.Document), diagnostic.Id),
                    diagnostic
                );
        }
    }

    private static SyntaxNode? Move(SyntaxNode root, AttributeSyntax attribute, TypeDeclarationSyntax request)
    {
        var tracked = root.TrackNodes(attribute, request);
        var target = tracked.GetCurrentNode(request)!;
        var updated = tracked.ReplaceNode(target, WithRules(root, target, [attribute.WithoutTrivia()]));
        return Remove(updated, updated.GetCurrentNode(attribute)!);
    }

    private static SyntaxNode? Remove(SyntaxNode root, AttributeSyntax attribute) =>
        attribute.Parent is AttributeListSyntax { Attributes.Count: 1 } list
            ? root.RemoveNode(list, list.GetLeadingTrivia().Any(trivia => !trivia.IsKind(SyntaxKind.WhitespaceTrivia)) ? SyntaxRemoveOptions.KeepLeadingTrivia : SyntaxRemoveOptions.KeepNoTrivia)
            : root.RemoveNode(attribute, SyntaxRemoveOptions.KeepNoTrivia);

    // The full name, which the simplifier shortens where the namespace is imported.
    private static AttributeSyntax Rule(string text)
    {
        var attribute = SyntaxFactory.ParseCompilationUnit($"[assembly: {text}]").AttributeLists[0].Attributes[0];
        var name = attribute.Name.ToString();
        if (name.EndsWith("Attribute", StringComparison.Ordinal)) name = name[..^"Attribute".Length];
        return attribute.WithName(SyntaxFactory.ParseName(name).WithAdditionalAnnotations(Simplifier.Annotation));
    }

    // Each on a line of its own, below the type's comments and its other attributes.
    private static TypeDeclarationSyntax WithRules(SyntaxNode root, TypeDeclarationSyntax type, IEnumerable<AttributeSyntax> rules)
    {
        var leading = type.GetLeadingTrivia();
        var indentation = leading.Count > 0 && leading[^1].IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(leading[^1]) : SyntaxFactory.TriviaList();
        var endOfLine = root.DescendantTrivia().FirstOrDefault(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia)) is { RawKind: not 0 } found ? found : SyntaxFactory.LineFeed;
        var lists = rules
                   .Select(rule => SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(rule)).WithLeadingTrivia(indentation).WithTrailingTrivia(endOfLine))
                   .ToArray();
        if (type.AttributeLists.Count > 0) return type.WithAttributeLists(type.AttributeLists.AddRange(lists));
        lists[0] = lists[0].WithLeadingTrivia(leading);
        return type.WithLeadingTrivia(indentation).WithAttributeLists(SyntaxFactory.List(lists));
    }
}
