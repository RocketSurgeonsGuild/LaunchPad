using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     The declaration of a member as another type has to say it: as it is written, comments and layout included, but with every type named in
///     full, as the other type can be in another namespace, and with the type arguments of a generic source for its type parameters.
/// </summary>
internal sealed class CopiedDeclaration
{
    private readonly MemberDeclarationSyntax _member;
    private readonly SemanticModel _model;
    private readonly INamedTypeSymbol _source;
    private readonly List<TextChange> _changes = [];

    private CopiedDeclaration(MemberDeclarationSyntax member, SemanticModel model, INamedTypeSymbol source)
    {
        _member = member;
        _model = model;
        _source = source;
    }

    /// <summary>The text of the declaration, without the indentation of its first line and without what ends its last one.</summary>
    /// <param name="member">The declaration.</param>
    /// <param name="compilation">The compilation it is in.</param>
    /// <param name="source">The type that declares it, with its type arguments.</param>
    /// <param name="target">The type that gets it.</param>
    /// <param name="hasBase">Whether that type has the base class of <paramref name="source" /> too.</param>
    /// <param name="excluded">The names that are left out, of a declaration of several fields.</param>
    /// <param name="indentation">What the other lines start with.</param>
    /// <param name="endOfLine">What ends a line.</param>
    public static string Text(
        MemberDeclarationSyntax member,
        Compilation compilation,
        INamedTypeSymbol source,
        INamedTypeSymbol target,
        bool hasBase,
        ICollection<string> excluded,
        string indentation,
        string endOfLine
    )
    {
        var declaration = new CopiedDeclaration(member, compilation.GetSemanticModel(member.SyntaxTree), source);
        declaration.NameTypes();
        declaration.ChangeModifiers(target, hasBase);
        if (member is BaseFieldDeclarationSyntax { Declaration.Variables: { Count: > 1 } variables }) declaration.LeaveOut(variables, excluded);
        return declaration.Write(indentation, endOfLine);
    }

    /// <summary>Whether the declaration has code, which can call extension methods: only the namespaces its file imports have those.</summary>
    public static bool HasCode(MemberDeclarationSyntax member) => member.DescendantNodes().Any(static node => node is BlockSyntax or ArrowExpressionClauseSyntax or EqualsValueClauseSyntax);

    private void NameTypes()
    {
        foreach (var name in _member.DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            if (FollowsAnother(name)) continue;
            if (_model.GetAliasInfo(name) is { Target: var target })
            {
                _changes.Add(new(name.Span, target is ITypeSymbol type ? TypeText(type, name) : target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
                continue;
            }

            var symbol = _model.GetSymbolInfo(name).Symbol;
            // The name of an attribute is its constructor.
            if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor) symbol = constructor.ContainingType;
            if (symbol is ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Type } parameter)
            {
                NameArgument(name, parameter);
            }
            else if (FullName(name, symbol) is { } fullName)
            {
                _changes.Add(new(name.Identifier.Span, fullName));
            }
        }
    }

    // Whether what is before the name says where it is from.
    private static bool FollowsAnother(SimpleNameSyntax name) => name.Parent switch
    {
        QualifiedNameSyntax qualified => qualified.Right == name,
        MemberAccessExpressionSyntax access => access.Name == name,
        AliasQualifiedNameSyntax or MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => true,
        NameMemberCrefSyntax { Parent: QualifiedCrefSyntax } => true,
        _ => false,
    };

    // The name without the type arguments, which are names of their own; null for one that stays as it is.
    private string? FullName(SimpleNameSyntax name, ISymbol? symbol)
    {
        return symbol switch
        {
            INamespaceSymbol => symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            // var and nint are names of types too, which the type itself doesn't have.
            INamedTypeSymbol type when type.Name == name.Identifier.ValueText || type.Name == name.Identifier.ValueText + "Attribute" => type.ContainingType is { } containing
                                ? TypeText(Around(containing, name), name) + "." + type.Identifier()
                                : ( type.ContainingNamespace.IsGlobalNamespace ? "global::" : type.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "." ) + type.Identifier(),
            // A constant of a type around the source, or one its file imports with using static. What the source declares itself is copied with it.
            IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true } or IEventSymbol { IsStatic: true } or IMethodSymbol { IsStatic: true, MethodKind: MethodKind.Ordinary }
                            when !DerivesFrom(_source, symbol.ContainingType) => TypeText(Around(symbol.ContainingType, name), name) + "." + symbol.Identifier(),
            _ => null,
        };
    }

    private void NameArgument(SimpleNameSyntax name, ITypeParameterSymbol parameter)
    {
        var argument = Constructed(parameter.ContainingType).TypeArguments[parameter.Ordinal];
        var text = TypeText(argument, name);
        switch (name.Parent)
        {
            // T? of a T that can be anything is int for int, and string? for string and for string?.
            case NullableTypeSyntax nullable:
                text = text.TrimEnd('?');
                if (argument.IsValueType && !parameter.HasValueTypeConstraint) _changes.Add(new(nullable.QuestionToken.Span, ""));
                break;
            case TypeOfExpressionSyntax or ObjectCreationExpressionSyntax or MemberAccessExpressionSyntax when argument.IsReferenceType:
                text = text.TrimEnd('?');
                break;
            default:
                break;
        }

        _changes.Add(new(name.Span, text));
    }

    // A cref has braces for the brackets, as it is in an attribute of XML, and nothing in it can be null.
    private static string TypeText(ITypeSymbol type, SyntaxNode place) =>
        place.FirstAncestorOrSelf<CrefSyntax>() is null ? type.FullyQualifiedNullable() : type.FullyQualified().Replace('<', '{').Replace('>', '}');

    // A cref names a generic type by its type parameters, except as the type of a parameter.
    private INamedTypeSymbol Around(INamedTypeSymbol type, SyntaxNode place) =>
        place.FirstAncestorOrSelf<CrefSyntax>() is { } && place.FirstAncestorOrSelf<CrefParameterSyntax>() is null ? type.OriginalDefinition : Constructed(type);

    // A type the source is in, or the source itself, with its type arguments.
    private INamedTypeSymbol Constructed(INamedTypeSymbol type)
    {
        foreach (var around in ContainingTypes.SelfAndAround(_source))
        {
            if (SymbolEqualityComparer.Default.Equals(around.OriginalDefinition, type.OriginalDefinition)) return around;
        }

        return type;
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol other)
    {
        for (var current = type; current is { }; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, other.OriginalDefinition)) return true;
        }

        return false;
    }

    // An abstract member becomes one with a value, a sealed type has no virtual ones, and one that overrides the base class needs that class.
    private void ChangeModifiers(INamedTypeSymbol target, bool hasBase)
    {
        foreach (var modifier in _member.Modifiers)
        {
            var isLeftOut = modifier.IsKind(SyntaxKind.AbstractKeyword)
             || modifier.IsKind(SyntaxKind.VirtualKeyword) && target.IsSealed
             || !hasBase && IsAboutBase(modifier) && !OverridesObject();
            if (isLeftOut) _changes.Add(new(TextSpan.FromBounds(modifier.SpanStart, modifier.GetNextToken().SpanStart), ""));
        }

        // What an interface declares is public without saying so.
        if (_source.TypeKind != TypeKind.Interface || _member.Modifiers.Any(static z => SyntaxFacts.IsAccessibilityModifier(z.Kind()))) return;
        if (_member is PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: { } } or MethodDeclarationSyntax { ExplicitInterfaceSpecifier: { } } or EventDeclarationSyntax { ExplicitInterfaceSpecifier: { } }) return;
        var start = _member.AttributeLists.Count == 0 ? _member.GetFirstToken() : _member.AttributeLists.Last().GetLastToken().GetNextToken();
        _changes.Add(new(new(start.SpanStart, 0), "public "));
    }

    private static bool IsAboutBase(SyntaxToken modifier) =>
        modifier.IsKind(SyntaxKind.OverrideKeyword) || modifier.IsKind(SyntaxKind.SealedKeyword) || modifier.IsKind(SyntaxKind.NewKeyword);

    private bool OverridesObject()
    {
        if (_model.GetDeclaredSymbol(_member) is not IMethodSymbol method) return false;
        while (method.OverriddenMethod is { } overridden) method = overridden;
        return method.ContainingType.SpecialType == SpecialType.System_Object;
    }

    private void LeaveOut(SeparatedSyntaxList<VariableDeclaratorSyntax> variables, ICollection<string> excluded)
    {
        var last = variables.LastIndexOf(variable => !excluded.Contains(variable.Identifier.ValueText));
        for (var i = 0; i < last; i++)
        {
            if (excluded.Contains(variables[i].Identifier.ValueText)) Remove(TextSpan.FromBounds(variables[i].SpanStart, variables[i + 1].SpanStart));
        }

        if (last < variables.Count - 1) Remove(TextSpan.FromBounds(variables[last].Span.End, variables.Last().Span.End));
    }

    private void Remove(TextSpan span)
    {
        _changes.RemoveAll(change => span.Contains(change.Span));
        _changes.Add(new(span, ""));
    }

    private string Write(string indentation, string endOfLine)
    {
        var text = _member.SyntaxTree.GetText();
        var root = _member.SyntaxTree.GetRoot();
        var builder = new StringBuilder();
        var position = Start();
        var first = text.Lines.GetLineFromPosition(position);
        var indented = 0;
        while (char.IsWhiteSpace(text[first.Start + indented])) indented++;

        // Two changes at one place are inserted text and the change of what follows it.
        foreach (var change in _changes.OrderBy(static change => change.Span.Start).ThenBy(static change => change.Span.Length))
        {
            Append(change.Span.Start);
            builder.Append(change.NewText);
            position = change.Span.End;
        }

        Append(_member.Span.End);
        return builder.ToString();

        // The text up to there. A line keeps what it is indented more than the first one, and one that starts inside a string stays as it is.
        void Append(int end)
        {
            while (position < end)
            {
                var line = text.Lines.GetLineFromPosition(position);
                var stop = Math.Min(line.End, end);
                builder.Append(text.ToString(TextSpan.FromBounds(position, stop)));
                position = stop;
                if (stop == end) return;
                position = line.EndIncludingLineBreak;
                if (IsInString(root, position))
                {
                    builder.Append(text.ToString(TextSpan.FromBounds(line.End, position)));
                    continue;
                }

                builder.Append(endOfLine);
                var next = text.Lines.GetLineFromPosition(position);
                while (position < next.End && position - next.Start < indented && char.IsWhiteSpace(text[position])) position++;
                if (position < next.End) builder.Append(indentation);
            }
        }
    }

    // The comments right before the member, after any directive: one that another member needs as well can't be copied with this one.
    private int Start()
    {
        var start = _member.SpanStart;
        foreach (var trivia in _member.GetLeadingTrivia().Reverse())
        {
            if (trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia)) break;
            if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)) start = trivia.FullSpan.Start;
        }

        return start;
    }

    private static bool IsInString(SyntaxNode root, int position)
    {
        var token = root.FindToken(position);
        return token.SpanStart < position && position < token.Span.End || token.IsKind(SyntaxKind.InterpolatedStringTextToken) && token.SpanStart == position;
    }
}
