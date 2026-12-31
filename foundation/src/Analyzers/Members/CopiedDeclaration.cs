using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     The declaration of a member as another type has to say it: as it is written, comments and layout included, but with every type named in
///     full, as the other type can be in another namespace, and with the type arguments of a generic source for its type parameters.
/// </summary>
internal sealed class CopiedDeclaration
{
    private readonly MemberDeclarationSyntax _member;
    private readonly SemanticModel _model;
    private readonly INamedTypeSymbol _source;
    private readonly INamedTypeSymbol _target;
    private readonly bool _hasBase;
    private readonly List<TextChange> _changes = [];

    private CopiedDeclaration(MemberDeclarationSyntax member, SemanticModel model, INamedTypeSymbol source, INamedTypeSymbol target, bool hasBase)
    {
        _member = member;
        _model = model;
        _source = source;
        _target = target;
        _hasBase = hasBase;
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
        var declaration = new CopiedDeclaration(member, compilation.GetSemanticModel(member.SyntaxTree), source, target, hasBase);
        declaration.NameTypes();
        declaration.ChangeModifiers(compilation);
        if (member is BaseFieldDeclarationSyntax { Declaration.Variables: { Count: > 1 } variables }) declaration.LeaveOut(variables, excluded);
        declaration.LeaveOutConditions();
        return declaration.Write(indentation, endOfLine);
    }

    /// <summary>Whether the declaration has code, which can call extension methods: only the namespaces its file imports, or is in, have those.</summary>
    public static bool HasCode(MemberDeclarationSyntax member) => member.DescendantNodes().Any(static node => node is BlockSyntax or ArrowExpressionClauseSyntax or EqualsValueClauseSyntax);

    /// <summary>Whether the declaration names something that isn't there yet, as another generator writes it, and so can't be named in full.</summary>
    public static bool HasUnknownName(MemberDeclarationSyntax member, Compilation compilation)
    {
        var model = compilation.GetSemanticModel(member.SyntaxTree);
        return member.DescendantNodes().OfType<SimpleNameSyntax>().Any(name => !FollowsAnother(name) && IsNotFound(name, model));
    }

    // Whether nothing has the name, but for what another generator may write.
    private static bool IsNotFound(SimpleNameSyntax name, SemanticModel model) =>
        model.GetAliasInfo(name) is { } alias ? alias.Target is IErrorTypeSymbol : !IsNameOf(name) && model.GetSymbolInfo(name) is { Symbol: null or IErrorTypeSymbol, CandidateSymbols.Length: 0 };

    private static bool IsNameOf(SimpleNameSyntax name) => name is { Identifier.ValueText: "nameof", Parent: InvocationExpressionSyntax };

    private void NameTypes()
    {
        // nameof can't have a name that starts with global::, nor the type argument of a generic source.
        foreach (var invocation in _member.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (invocation is not { Expression: SimpleNameSyntax function, ArgumentList.Arguments: [{ Expression: var argument }] } || !IsNameOf(function)) continue;
            if (_model.GetSymbolInfo(argument).Symbol is INamespaceSymbol or INamedTypeSymbol or ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Type }
             && _model.GetConstantValue(invocation) is { HasValue: true, Value: string text })
            {
                Replace(invocation.Span, SymbolDisplay.FormatLiteral(text, quote: true));
            }
        }

        TextSpan[] names = [.. _changes.Select(static change => change.Span)];
        foreach (var name in _member.DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            if (names.Any(span => span.Contains(name.Span))) continue;
            // An alias says what is before the name after it: T::StringBuilder.
            if (name.Parent is AliasQualifiedNameSyntax qualified && qualified.Alias == name)
            {
                if (_model.GetAliasInfo(name) is { Target: INamespaceSymbol { IsGlobalNamespace: false } space })
                    _changes.Add(new(TextSpan.FromBounds(name.SpanStart, qualified.ColonColonToken.Span.End), space.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "."));
                continue;
            }

            if (FollowsAnother(name))
            {
                // The source, before the name of an enum or a delegate in it that the target gets one of its own of.
                if (Before(name) is { } before && SymbolOf(name) is INamedTypeSymbol nested && IsCopied(nested)) Replace(before.Span, _target.FullyQualified());
                continue;
            }

            if (_model.GetAliasInfo(name) is { Target: var target })
            {
                if (target is not IErrorTypeSymbol) _changes.Add(new(name.Span, target is ITypeSymbol type ? TypeText(type, name) : target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
                continue;
            }

            var symbol = SymbolOf(name);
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

    // The name of an attribute is its constructor.
    private ISymbol? SymbolOf(SimpleNameSyntax name) => _model.GetSymbolInfo(name).Symbol is var symbol && symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor ? constructor.ContainingType : symbol;

    // What is before the name says where it is from.
    private static SyntaxNode? Before(SimpleNameSyntax name) => name.Parent switch
    {
        QualifiedNameSyntax qualified when qualified.Right == name => qualified.Left,
        MemberAccessExpressionSyntax access when access.Name == name => access.Expression,
        _ => null,
    };

    private bool IsCopied(INamedTypeSymbol type) => InheritFromMembers.IsCopiedType(_model.Compilation, _target, _source, type);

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
            IErrorTypeSymbol => null,
            INamedTypeSymbol type when IsCopied(type) => null,
            INamespaceSymbol => symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            // var and nint are names of types too, which the type itself doesn't have.
            INamedTypeSymbol type when type.Name == name.Identifier.ValueText || type.Name == name.Identifier.ValueText + "Attribute" => type.ContainingType is { } containing
                                ? TypeText(Around(containing, name), name) + "." + type.Identifier()
                                : ( type.ContainingNamespace.IsGlobalNamespace ? "global::" : type.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "." ) + type.Identifier(),
            // A constant of a type around the source, or one its file imports with using static. What the source declares itself is copied with it.
            IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true } or IEventSymbol { IsStatic: true } or IMethodSymbol { IsStatic: true, MethodKind: MethodKind.Ordinary }
                            when !IsCopied(symbol.ContainingType) && !IsInherited(symbol.ContainingType) => TypeText(Around(symbol.ContainingType, name), name) + "." + symbol.Identifier(),
            _ => null,
        };
    }

    private void NameArgument(SimpleNameSyntax name, ITypeParameterSymbol parameter)
    {
        var argument = Constructed(parameter.ContainingType).TypeArguments[parameter.Ordinal];
        var text = TypeText(argument, name);
        // T[] of an array: the brackets of T go behind those that are there, as int[][,] is an array of int[,]. Those of an array that can be null stay.
        if (name.Parent is ArrayTypeSyntax outer && outer.ElementType == name && argument is IArrayTypeSymbol { NullableAnnotation: not NullableAnnotation.Annotated })
        {
            var brackets = "";
            var element = argument;
            while (element is IArrayTypeSymbol { NullableAnnotation: not NullableAnnotation.Annotated } array)
            {
                brackets += "[" + new string(',', array.Rank - 1) + "]";
                element = array.ElementType;
            }

            _changes.Add(new(name.Span, TypeText(element, name)));
            _changes.Add(new(new(outer.Span.End, 0), brackets));
            return;
        }

        switch (name.Parent)
        {
            // T? of a T that can be anything is int for int, int? for int?, and string? for string and for string?.
            case NullableTypeSyntax nullable when argument.IsValueType:
                if (!parameter.HasValueTypeConstraint) _changes.Add(new(nullable.QuestionToken.Span, ""));
                break;
            // Nothing is looked for by a type that can be null.
            case PatternSyntax or CatchDeclarationSyntax or CaseSwitchLabelSyntax or ParenthesizedExpressionSyntax:
            case NullableTypeSyntax or TypeOfExpressionSyntax or ObjectCreationExpressionSyntax or MemberAccessExpressionSyntax or BinaryExpressionSyntax when argument.IsReferenceType:
                text = text.TrimEnd('?');
                break;
            // An attribute of XML can't have the brackets of a type.
            case XmlNameAttributeSyntax { Parent: XmlEmptyElementSyntax element }:
                _changes.Add(new(element.Span, "<c>" + argument.ToDisplayString().Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;") + "</c>"));
                return;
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

    // Whether the target has what the type declares: the source itself, or its base class where the target has that too.
    private bool IsInherited(INamedTypeSymbol other)
    {
        for (var current = _source; current is { } && ( _hasBase || SymbolEqualityComparer.Default.Equals(current, _source) ); current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, other.OriginalDefinition)) return true;
        }

        return false;
    }

    // An abstract member becomes one with a value, a sealed type has no virtual ones, and one that overrides the base class needs that class.
    private void ChangeModifiers(Compilation compilation)
    {
        var isOverride = _member.Modifiers.Any(SyntaxKind.OverrideKeyword) && ( _hasBase || OverridesObject() );
        // It can hide something else here than where it is copied from.
        var hides = !isOverride
         && _member switch
         {
             PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: null } property => InheritFromMembers.HidesBase(compilation, _target, property.Identifier.ValueText),
             BaseFieldDeclarationSyntax field => field.Declaration.Variables.Any(z => InheritFromMembers.HidesBase(compilation, _target, z.Identifier.ValueText)),
             _ => false,
         };
        foreach (var modifier in _member.Modifiers)
        {
            var isLeftOut = modifier.IsKind(SyntaxKind.AbstractKeyword)
             || modifier.IsKind(SyntaxKind.VirtualKeyword) && _target.IsSealed
             || IsOfStruct(modifier)
             || IsAboutBase(modifier) && !isOverride && !( modifier.IsKind(SyntaxKind.NewKeyword) && ( hides || _hasBase && _source.TypeKind != TypeKind.Interface ) );
            if (isLeftOut) LeaveOut(modifier);
            else if (!isOverride) HideProtected(modifier, _member.Modifiers);
        }

        if (_member is BasePropertyDeclarationSyntax { AccessorList: { } accessors })
        {
            foreach (var accessor in accessors.Accessors)
            {
                foreach (var modifier in accessor.Modifiers)
                {
                    if (IsOfStruct(modifier)) LeaveOut(modifier);
                    else if (!isOverride && IsAsVisible(accessor.Modifiers)) LeaveOut(modifier);
                    else if (!isOverride) HideProtected(modifier, accessor.Modifiers);
                }
            }
        }

        // Without the member it overrides a copy doesn't have what that one says.
        if (!isOverride && _model.GetDeclaredSymbol(_member) is IPropertySymbol copied && ServerFilled.InheritedAttribute(copied, compilation) is { } mark)
        {
            _changes.Add(new(new(_member.GetFirstToken().SpanStart, 0), "[global::" + mark + "] "));
        }

        if (hides && !_member.Modifiers.Any(SyntaxKind.NewKeyword)) _changes.Add(new(new(AfterAttributes().SpanStart, 0), "new "));

        // What an interface declares is public without saying so.
        if (_source.TypeKind != TypeKind.Interface || _member.Modifiers.Any(static z => SyntaxFacts.IsAccessibilityModifier(z.Kind()))) return;
        if (_member is PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: { } } or MethodDeclarationSyntax { ExplicitInterfaceSpecifier: { } } or EventDeclarationSyntax { ExplicitInterfaceSpecifier: { } }) return;
        _changes.Add(new(new(AfterAttributes().SpanStart, 0), "public "));
    }

    private SyntaxToken AfterAttributes() => _member.AttributeLists.Count == 0 ? _member.GetFirstToken() : _member.AttributeLists.Last().GetLastToken().GetNextToken();

    // Nothing derives from a sealed type, and the compiler warns about what is there for such a type.
    private void HideProtected(SyntaxToken modifier, SyntaxTokenList modifiers)
    {
        if (!_target.IsSealed || !modifier.IsKind(SyntaxKind.ProtectedKeyword)) return;
        if (modifiers.Any(SyntaxKind.InternalKeyword) || modifiers.Any(SyntaxKind.PrivateKeyword)) LeaveOut(modifier);
        else _changes.Add(new(modifier.Span, "private"));
    }

    // An accessor says only that it is less visible than its member, which is internal or private in a sealed type where it was protected.
    private bool IsAsVisible(SyntaxTokenList accessor) =>
        _target.IsSealed
     && _member.Modifiers.Any(SyntaxKind.ProtectedKeyword)
     && accessor.Any(static z => SyntaxFacts.IsAccessibilityModifier(z.Kind()))
     && ( !_member.Modifiers.Any(SyntaxKind.InternalKeyword) || accessor.Any(SyntaxKind.InternalKeyword) && !accessor.Any(SyntaxKind.ProtectedKeyword) );

    private void LeaveOut(SyntaxToken modifier) => _changes.Add(new(TextSpan.FromBounds(modifier.SpanStart, modifier.GetNextToken().SpanStart), ""));

    // A method or an accessor of a struct can be readonly, one of a class can't.
    private bool IsOfStruct(SyntaxToken modifier) => _source.TypeKind == TypeKind.Struct && modifier.IsKind(SyntaxKind.ReadOnlyKeyword) && _member is not FieldDeclarationSyntax;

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

    // What a condition leaves out isn't copied, and then the condition says nothing. Its start or end, or that of a region, can be outside the member.
    private void LeaveOutConditions()
    {
        var text = _member.SyntaxTree.GetText();
        foreach (var trivia in _member.DescendantTrivia())
        {
            if (trivia.SpanStart < _member.SpanStart || trivia.SpanStart >= _member.Span.End) continue;
            if (trivia.IsKind(SyntaxKind.DisabledTextTrivia)
             || trivia.IsKind(SyntaxKind.IfDirectiveTrivia)
             || trivia.IsKind(SyntaxKind.ElifDirectiveTrivia)
             || trivia.IsKind(SyntaxKind.ElseDirectiveTrivia)
             || trivia.IsKind(SyntaxKind.EndIfDirectiveTrivia)
             || trivia.IsKind(SyntaxKind.RegionDirectiveTrivia)
             || trivia.IsKind(SyntaxKind.EndRegionDirectiveTrivia))
            {
                // Whole lines, each with the end of the one before it, so the lines around them stay as they are.
                var last = text.Lines.GetLineFromPosition(Math.Max(trivia.SpanStart, trivia.FullSpan.End - 1));
                var first = text.Lines.GetLineFromPosition(trivia.SpanStart);
                Remove(TextSpan.FromBounds(text.Lines[first.LineNumber - 1].End, last.End));
            }
        }
    }

    private void Remove(TextSpan span) => Replace(span, "");

    private void Replace(TextSpan span, string text)
    {
        _changes.RemoveAll(change => span.Contains(change.Span));
        _changes.Add(new(span, text));
    }

    private string Write(string indentation, string endOfLine)
    {
        var text = _member.SyntaxTree.GetText();
        var root = _member.SyntaxTree.GetRoot();
        var builder = new StringBuilder();
        var start = Start();
        var position = start;
        var first = text.Lines.GetLineFromPosition(position);
        var indented = 0;
        while (char.IsWhiteSpace(text[first.Start + indented])) indented++;

        // Two changes at one place are inserted text and the change of what follows it.
        foreach (var change in _changes.Where(change => change.Span.Start >= start).OrderBy(static change => change.Span.Start).ThenBy(static change => change.Span.Length))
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
