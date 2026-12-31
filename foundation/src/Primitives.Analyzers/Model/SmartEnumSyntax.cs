using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>What the declaration of a smart enum says: which of its static fields and properties are its members, and what class each is made of.</summary>
internal static class SmartEnumSyntax
{
    internal enum MemberDeclaration
    {
        // Not a static field or property of the smart enum's own type: data, or nothing the generator reads.
        NotOfItsType,

        // A static property of the smart enum's type computed from another member (`=> Pending`), or without an initializer.
        Computed,

        // A static field or property of the smart enum's type with an initializer that isn't public, readonly or get-only.
        NotAMember,

        // A public static readonly field, or a public get-only static property with an initializer, of the smart enum's type.
        Member,
    }

    /// <summary>What a static field or property of a smart enum declares.</summary>
    public static MemberDeclaration ReadMemberDeclaration(ISymbol symbol, INamedTypeSymbol type, CancellationToken cancellationToken) =>
        !IsStaticOfItsType(symbol, type)
            ? MemberDeclaration.NotOfItsType
            : symbol switch
            {
                IFieldSymbol field => field is { IsReadOnly: true, DeclaredAccessibility: Accessibility.Public } ? MemberDeclaration.Member : MemberDeclaration.NotAMember,
                IPropertySymbol property => Initializer(property, cancellationToken) is null
                    ? MemberDeclaration.Computed
                    : property is { SetMethod: null, DeclaredAccessibility: Accessibility.Public }
                        ? MemberDeclaration.Member
                        : MemberDeclaration.NotAMember,
                _ => MemberDeclaration.NotOfItsType,
            };

    /// <summary>
    ///     Whether <paramref name="symbol" /> is a static field or property of the smart enum <paramref name="type" />, however its type is spelled
    ///     (<c>Level</c>, <c>Sample.Level</c>, <c>global::Sample.Level</c>, an alias): what may be one of its members.
    /// </summary>
    public static bool IsStaticOfItsType(ISymbol symbol, INamedTypeSymbol type) => symbol switch
    {
        IFieldSymbol { IsStatic: true } field => SymbolEqualityComparer.Default.Equals(field.Type, type),
        IPropertySymbol { IsStatic: true } property => SymbolEqualityComparer.Default.Equals(property.Type, type),
        _ => false,
    };

    /// <summary>The initializer of a member's field or property.</summary>
    public static ExpressionSyntax? Initializer(ISymbol symbol, CancellationToken cancellationToken) => SingleSyntax(symbol, cancellationToken) switch
    {
        VariableDeclaratorSyntax { Initializer.Value: var v } => v,
        PropertyDeclarationSyntax { Initializer.Value: var v } => v,
        _ => null,
    };

    /// <summary>
    ///     A smart enum is a closed class: its own members are the only classes that derive from it. <c>closed</c> may be on any of its declarations.
    /// </summary>
    public static bool IsClosed(INamedTypeSymbol type, CancellationToken cancellationToken) =>
        type.DeclaringSyntaxReferences
            .Select(z => z.GetSyntax(cancellationToken))
            .OfType<TypeDeclarationSyntax>()
            .Any(static z => z.Modifiers.Any(static m => m.ValueText == "closed"));

    /// <summary>
    ///     The classes of a closed smart enum's members, by their names in the smart enum (<c>Pending_</c>): from its members made with
    ///     <c>new Member_(...)</c> when it is declared in source, where the generator writes them in the same run, or from the sealed classes
    ///     nested in it that derive from it when it comes from a referenced assembly. Empty for anything else.
    /// </summary>
    public static IEnumerable<string> SmartEnumMemberClasses(INamedTypeSymbol type, Compilation compilation, CancellationToken cancellationToken)
    {
        if (type is not { TypeKind: TypeKind.Class, IsRecord: false }) yield break;
        if (type.DeclaringSyntaxReferences.IsEmpty)
        {
            foreach (var nested in type.GetTypeMembers())
            {
                if (nested is { TypeKind: TypeKind.Class, IsSealed: true, IsGenericType: false }
                 && SymbolEqualityComparer.Default.Equals(nested.BaseType, type)
                 && compilation.IsSymbolAccessibleWithin(nested, compilation.Assembly))
                {
                    yield return nested.Name;
                }
            }

            yield break;
        }

        foreach (var symbol in type.GetMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (symbol.IsImplicitlyDeclared || ReadMemberDeclaration(symbol, type, cancellationToken) != MemberDeclaration.Member) continue;
            var className = symbol.Name + "_";
            if (Initializer(symbol, cancellationToken) is ObjectCreationExpressionSyntax creation
             && IsMemberClass(creation.Type, className, type, compilation.GetSemanticModel(creation.SyntaxTree), cancellationToken))
            {
                yield return className;
            }
        }
    }

    /// <summary>
    ///     Whether <paramref name="created" />, the type a member's <c>new</c> names, is the member's class <paramref name="className" />, by its
    ///     rightmost name (<c>Pending_</c>, <c>OrderStatus.Pending_</c>, <c>global::Sample.OrderStatus.Pending_</c>): one the generator writes, so
    ///     it doesn't exist yet (and a qualified name must then name it in the smart enum), or the application's own part of it, nested in the
    ///     smart enum (where a member overrides behaviour), which the generator completes.
    /// </summary>
    public static bool IsMemberClass(TypeSyntax created, string className, INamedTypeSymbol smartEnum, SemanticModel model, CancellationToken cancellationToken)
    {
        IdentifierNameSyntax name;
        NameSyntax? container;
        switch (created)
        {
            case IdentifierNameSyntax identifier:
                (name, container) = (identifier, null);
                break;
            case QualifiedNameSyntax { Right: IdentifierNameSyntax right } qualified:
                (name, container) = (right, qualified.Left);
                break;
            case AliasQualifiedNameSyntax { Name: IdentifierNameSyntax right } aliased:
                (name, container) = (right, aliased);
                break;
            default:
                return false;
        }

        return name.Identifier.ValueText == className && model.GetTypeInfo(created, cancellationToken).Type switch
        {
            // global::Pending_ names a type of the global namespace, never one nested in the smart enum.
            null or IErrorTypeSymbol => container switch
            {
                null => true,
                AliasQualifiedNameSyntax => false,
                _ => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(container, cancellationToken).Symbol, smartEnum),
            },
            INamedTypeSymbol { TypeKind: TypeKind.Class } named => SymbolEqualityComparer.Default.Equals(named.ContainingType, smartEnum),
            _ => false,
        };
    }

    /// <summary>The one declaration of a field or property (a partial property has two, and is neither a member nor data).</summary>
    public static SyntaxNode? SingleSyntax(ISymbol symbol, CancellationToken cancellationToken) =>
        symbol.DeclaringSyntaxReferences is [var only] ? only.GetSyntax(cancellationToken) : null;
}
