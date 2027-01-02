using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>
///     The domain primitives a project declares itself. Rocket.Surgery.LaunchPad.Primitives completes such a type with a generator of its own,
///     and one generator can't see what another writes: in the compilation a generator here is given, the type has its primitive attribute and
///     none of the members and interfaces it will have. A domain primitive of a referenced assembly has them all.
/// </summary>
internal static class DeclaredPrimitives
{
    private const string PrimitivesNamespace = "Rocket.Surgery.LaunchPad.Primitives";

    // The attributes are written into each project by the domain primitive generator, as its first output, which every generator sees.
    private const string PrimitiveAttributeName = "PrimitiveAttribute";

    /// <summary>
    ///     Whether the domain primitive generator makes the type an <c>IParsable&lt;T&gt;</c>, with public <c>Parse</c> and <c>TryParse</c>
    ///     methods: every domain primitive with one value and every smart enum, and no value object.
    /// </summary>
    /// <param name="type">A type, which may be a Nullable&lt;T&gt;.</param>
    public static bool IsParsable(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var argument] }) type = argument;
        if (type is not INamedTypeSymbol { IsGenericType: false, DeclaringSyntaxReferences.Length: > 0, TypeKind: TypeKind.Class or TypeKind.Struct }) return false;
        foreach (var attribute in type.GetAttributes())
        {
            if (KindOf(attribute.AttributeClass) is { } kind) return kind is not ( "ValueObject" or "Money" or "DateRange" or "TimeRange" );
        }

        return false;
    }

    // "StrongId" for StrongIdAttribute<T>, or null for an attribute that isn't one of the primitive kinds.
    private static string? KindOf(INamedTypeSymbol? attribute)
    {
        if (attribute is null) return null;
        for (var current = attribute.BaseType; current is not null; current = current.BaseType)
        {
            if (current.Name == PrimitiveAttributeName && current.ContainingNamespace?.ToDisplayString() == PrimitivesNamespace)
                return attribute.Name.EndsWith("Attribute", StringComparison.Ordinal) ? attribute.Name[..^"Attribute".Length] : attribute.Name;
        }

        return null;
    }
}
