using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>Which types an entity tag can be, on a request (<c>[IfMatch]</c>) and on a response (<c>[ETag]</c>).</summary>
internal static class EntityTagTypes
{
    /// <summary>The type an entity tag member converts to: the underlying type of a Nullable&lt;T&gt;, a byte[] as it is.</summary>
    public static ITypeSymbol Underlying(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;

    /// <summary>
    ///     How a member of a type is read and written: a string, a byte[] (base 64) or a type that is both <c>ISpanParsable&lt;T&gt;</c> and
    ///     <c>ISpanFormattable</c> (invariant culture). None for any other type.
    /// </summary>
    public static EntityTagKind KindOf(ITypeSymbol type)
    {
        type = Underlying(type);
        if (type.SpecialType == SpecialType.System_String) return EntityTagKind.String;
        if (type is IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Byte }) return EntityTagKind.Bytes;
        var parsable = type.AllInterfaces.Any(
            i => i.Is("System.ISpanParsable`1") && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated), type.WithNullableAnnotation(NullableAnnotation.NotAnnotated))
        );
        return !parsable || !type.AllInterfaces.Any(i => i.Is("System.ISpanFormattable"))
            ? EntityTagKind.None
            : type.IsValueType ? EntityTagKind.Value : EntityTagKind.Object;
    }
}
