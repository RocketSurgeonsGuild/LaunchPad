using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Rocket.Surgery.LaunchPad.Analyzers;

internal static class SyntaxExtensions
{
    public static CompilationUnitSyntax AddSharedTrivia(this CompilationUnitSyntax source)
    {
        return source
              .WithLeadingTrivia(
                   Trivia(NullableDirectiveTrivia(Token(SyntaxKind.EnableKeyword), true)),
                   Trivia(
                       PragmaWarningDirectiveTrivia(Token(SyntaxKind.DisableKeyword), true)
                          .WithErrorCodes(SeparatedList(List(DisabledWarnings.Value)))
                   )
               )
              .WithTrailingTrivia(
                   Trivia(
                       PragmaWarningDirectiveTrivia(Token(SyntaxKind.RestoreKeyword), true)
                          .WithErrorCodes(SeparatedList(List(DisabledWarnings.Value)))
                   ),
                   Trivia(NullableDirectiveTrivia(Token(SyntaxKind.RestoreKeyword), true)),
                   CarriageReturnLineFeed
               );
    }

    private static readonly string[] _disabledWarnings =
    [
        "CA1002",
        "CA1034",
        "CA1822",
        "CS0105",
        "CS0612",
        "CS0618",
        "CS1573",
        "CS1591",
        "CS8602",
        "CS8603",
        "CS8618",
        "CS8669",
    ];

    /// <summary>The warnings every generated file disables, as the <c>#pragma warning</c> directive lists them.</summary>
    public static readonly string DisabledWarningsText = string.Join(", ", _disabledWarnings);

    private static readonly Lazy<ImmutableArray<ExpressionSyntax>> DisabledWarnings = new(
        () => [.. _disabledWarnings.Select(z => (ExpressionSyntax)IdentifierName(z))]
    );
}
