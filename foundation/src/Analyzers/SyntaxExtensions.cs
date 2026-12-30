using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Rocket.Surgery.LaunchPad.Analyzers;

internal static class SyntaxExtensions
{
    public static TypeSyntax EnsureNullable(this TypeSyntax typeSyntax, NullableAnnotation? annotation = null)
    {
        return annotation.HasValue && annotation == NullableAnnotation.Annotated
            ? typeSyntax
            : typeSyntax as NullableTypeSyntax ?? NullableType(typeSyntax);
    }

    public static TypeSyntax EnsureNotNullable(this TypeSyntax typeSyntax) => typeSyntax is NullableTypeSyntax nts ? nts.ElementType : typeSyntax;

    public static IEnumerable<TypeDeclarationSyntax> GetParentDeclarationsWithSelf(
        this TypeDeclarationSyntax source
    )
    {
        yield return source;
        var parent = source.Parent;
        while (parent is TypeDeclarationSyntax parentSyntax)
        {
            yield return parentSyntax;
            parent = parentSyntax.Parent;
        }
    }

    public static IEnumerable<INamedTypeSymbol> GetParentDeclarationsWithSelf(
        this INamedTypeSymbol source
    )
    {
        yield return source;
        var parent = source.ContainingType;
        while (parent is { } parentSymbol)
        {
            yield return parentSymbol;
            parent = parentSymbol.ContainingType;
        }
    }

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


    public static TypeDeclarationSyntax ReparentDeclaration(
        this TypeDeclarationSyntax classToNest,
        List<DiagnosticInfo> diagnostics,
        TypeDeclarationSyntax source
    )
    {
        var parent = source.Parent;
        while (parent is TypeDeclarationSyntax parentSyntax)
        {
            classToNest = ( parentSyntax is RecordDeclarationSyntax
                              ? (TypeDeclarationSyntax)RecordDeclaration(Token(SyntaxKind.RecordKeyword), parentSyntax.Identifier)
                              : ClassDeclaration(parentSyntax.Identifier) )
                         .WithModifiers(WithoutTrivia(parentSyntax.Modifiers))
                         .WithOpenBraceToken(Token(SyntaxKind.OpenBraceToken))
                         .WithCloseBraceToken(Token(SyntaxKind.CloseBraceToken))
                         .AddMembers(classToNest);

            if (!parentSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(parentSyntax.Identifier.GetLocation()), parentSyntax.GetFullMetadataName()));
            }

            parent = parentSyntax.Parent;
        }

        return classToNest;
    }

    private static SyntaxTokenList WithoutTrivia(SyntaxTokenList tokens)
    {
        var withoutTrivia = new SyntaxToken[tokens.Count];
        for (var i = 0; i < tokens.Count; i++)
        {
            withoutTrivia[i] = tokens[i].WithoutTrivia();
        }

        return TokenList(withoutTrivia);
    }

    public static string GetFullMetadataName(this TypeDeclarationSyntax? source)
    {
        if (source is null)
            return string.Empty;

        var sb = new StringBuilder(source.Identifier.Text);

        var parent = source.Parent;
        while (parent is { })
        {
            if (parent is TypeDeclarationSyntax tds)
            {
                sb.Insert(0, '+');
                sb.Insert(0, tds.Identifier.Text);
            }
            else if (parent is NamespaceDeclarationSyntax nds)
            {
                sb.Insert(0, '.');
                sb.Insert(0, nds.Name.ToString());
                break;
            }

            parent = parent.Parent;
        }

        return sb.ToString();
    }

    public static string GetFullMetadataName(this ISymbol? s)
    {
        if (s == null || IsRootNamespace(s)) return string.Empty;

        var sb = new StringBuilder(s.MetadataName);
        var last = s;

        s = s.ContainingSymbol;

        while (!IsRootNamespace(s))
        {
            if (s is ITypeSymbol && last is ITypeSymbol)
                sb.Insert(0, '+');
            else
                sb.Insert(0, '.');

            sb.Insert(0, s.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            s = s.ContainingSymbol;
        }

        return sb.ToString();

        static bool IsRootNamespace(ISymbol symbol) => symbol is INamespaceSymbol s && s.IsGlobalNamespace;
    }

    public static string? GetSyntaxName(this NameSyntax nameSyntax)
    {
        return nameSyntax switch
        {
            SimpleNameSyntax sns => sns.Identifier.Text,
            QualifiedNameSyntax qns => qns.Right.Identifier.Text,
            AliasQualifiedNameSyntax aqns => aqns.Name.Identifier.Text,
            _ => null,
        };
    }

    public static bool ContainsAttribute(this TypeDeclarationSyntax syntax, string attributePrefixes) => syntax.AttributeLists.ContainsAttribute(attributePrefixes); // string is comma separated

    public static bool ContainsAttribute(this AttributeListSyntax list, string attributePrefixes) // string is comma separated
    {
        if (list is { Attributes.Count: 0, })
            return false;
        var names = GetNames(attributePrefixes);

        foreach (var item in list.Attributes)
        {
            if (item.Name.GetSyntaxName() is { } n && names.Contains(n))
                return true;
        }

        return false;
    }

    public static bool ContainsAttribute(this in SyntaxList<AttributeListSyntax> list, string attributePrefixes) // string is comma separated
    {
        if (list is { Count: 0, })
            return false;
        var names = GetNames(attributePrefixes);

        foreach (var item in list)
        {
            foreach (var attribute in item.Attributes)
            {
                if (attribute.Name.GetSyntaxName() is { } n && names.Contains(n))
                    return true;
            }
        }

        return false;
    }

    public static AttributeSyntax? GetAttribute(this TypeDeclarationSyntax syntax, string attributePrefixes) => syntax.AttributeLists.GetAttribute(attributePrefixes); // string is comma separated

    public static AttributeSyntax? GetAttribute(this AttributeListSyntax list, string attributePrefixes) // string is comma separated
    {
        if (list is { Attributes.Count: 0, })
            return null;
        var names = GetNames(attributePrefixes);

        foreach (var item in list.Attributes)
        {
            if (item.Name.GetSyntaxName() is { } n && names.Contains(n))
                return item;
        }

        return null;
    }

    public static AttributeSyntax? GetAttribute(this in SyntaxList<AttributeListSyntax> list, string attributePrefixes) // string is comma separated
    {
        if (list is { Count: 0, })
            return null;
        var names = GetNames(attributePrefixes);

        foreach (var item in list)
        {
            foreach (var attribute in item.Attributes)
            {
                if (attribute.Name.GetSyntaxName() is { } n && names.Contains(n))
                    return attribute;
            }
        }

        return null;
    }

    public static bool IsAttribute(this AttributeSyntax attributeSyntax, string attributePrefixes) // string is comma separated
    {
        var names = GetNames(attributePrefixes);
        return attributeSyntax.Name.GetSyntaxName() is { } n && names.Contains(n);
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

    private static readonly ConcurrentDictionary<string, HashSet<string>> AttributeNames = new();

    private static HashSet<string> GetNames(string attributePrefixes)
    {
        if (!AttributeNames.TryGetValue(attributePrefixes, out var names))
        {
            names = [with(attributePrefixes.Split(',').SelectMany(z => new[] { z, z + "Attribute", }))];
            AttributeNames.TryAdd(attributePrefixes, names);
        }

        return names;
    }
}
