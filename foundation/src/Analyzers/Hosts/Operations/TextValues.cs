using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     How the text of a route, query or header value becomes the value of a member: which types can be read from one, and how.
/// </summary>
internal static class TextValues
{
    /// <summary>Whether one text is a value of the type, or, where a value may be repeated, several texts are an array of it.</summary>
    public static (bool IsReadable, bool IsCollection) Read(ITypeSymbol type, bool allowCollection)
    {
        if (IsSimple(type)) return (true, false);
        return allowCollection && type is IArrayTypeSymbol { ElementType: var element } && IsSimple(element) ? (true, true) : (false, false);
    }

    /// <summary>The type a single route, query or header value parses to: the element of an array, the underlying type of a Nullable&lt;T&gt;.</summary>
    public static ITypeSymbol Element(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) type = array.ElementType;
        return type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
    }

    public static ParseKind ParseKindOf(ITypeSymbol type) => type switch
    {
        { SpecialType: SpecialType.System_String } => ParseKind.String,
        { TypeKind: TypeKind.Enum } => ParseKind.Enum,
        _ when type.Is("System.Uri") => ParseKind.Uri,
        _ when type.AllInterfaces.FirstOrDefault(i => i.Is("System.IParsable`1")) is { } parsable => ImplementsExplicitly(type, parsable) ? ParseKind.ParsableExplicitly : ParseKind.Parsable,
        // A domain primitive of this project, whose IParsable<T> the domain primitive generator writes
        _ when DeclaredPrimitives.IsParsable(type) => ParseKind.Parsable,
        _ when TryParseMethods(type).Any(m => m.Parameters.Length == 3 && m.Parameters[1].Type.Is("System.IFormatProvider")) => ParseKind.TryParseWithProvider,
        _ when TryParseMethods(type).Any(m => m.Parameters.Length == 2 && m.Parameters[1].RefKind == RefKind.Out) => ParseKind.TryParse,
        _ => ParseKind.None,
    };

    /// <summary>Whether a type that can't be read from a text holds members of its own, rather than lacking a way to parse it.</summary>
    public static bool IsComplex(ITypeSymbol type) => type.TypeKind is TypeKind.Class or TypeKind.Interface && type.SpecialType != SpecialType.System_String || type is IArrayTypeSymbol;

    /// <summary>Whether the type is an array of a Nullable&lt;T&gt;, one of whose values may be empty.</summary>
    public static bool HasNullableItems(ITypeSymbol type) =>
        type is IArrayTypeSymbol { ElementType: INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } };

    // bool, char and any type that says `static bool IParsable<T>.TryParse(...)`: the method is the interface's only, not one of the type itself.
    private static bool ImplementsExplicitly(ITypeSymbol type, INamedTypeSymbol parsable) =>
        parsable.GetMembers("TryParse").FirstOrDefault() is { } declared
     && type.FindImplementationForInterfaceMember(declared) is IMethodSymbol { MethodKind: MethodKind.ExplicitInterfaceImplementation };

    // Static bool TryParse(string, ...) methods.
    private static IEnumerable<IMethodSymbol> TryParseMethods(ITypeSymbol type) =>
        type.GetMembers("TryParse")
            .OfType<IMethodSymbol>()
            .Where(m => m.IsStatic && m.ReturnType.SpecialType == SpecialType.System_Boolean && m.Parameters.Length > 0 && m.Parameters[0].Type.SpecialType == SpecialType.System_String);

    private static bool IsSimple(ITypeSymbol type) => type switch
    {
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable => IsSimple(nullable.TypeArguments[0]),
        { SpecialType: >= SpecialType.System_Boolean and <= SpecialType.System_String or SpecialType.System_DateTime } => true,
        { TypeKind: TypeKind.Enum } => true,
        _ => type.MetadataName() is "System.Guid" or "System.DateTimeOffset" or "System.DateOnly" or "System.TimeOnly" or "System.TimeSpan" or "System.Uri" or "System.Version"
         || type.AllInterfaces.Any(i => i.Is("System.IParsable`1"))
         || DeclaredPrimitives.IsParsable(type)
         || TryParseMethods(type).Any(m => m.Parameters.Length is 2 or 3 && m.Parameters[^1].RefKind == RefKind.Out),
    };
}
