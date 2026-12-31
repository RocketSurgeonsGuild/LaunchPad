using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>Reads the values a value object holds: those of its kind, or the properties an application declares.</summary>
internal static class ValueObjectReader
{
    /// <summary>The values, or null, with a diagnostic, where there are none or one has the name of the type.</summary>
    public static EquatableArray<MemberInfo>? Read(DeclaredPrimitive declaration)
    {
        var isDeclared = declaration.Kind == "ValueObject";
        var members = isDeclared ? Declared(declaration) : declaration.Kind == "Money" ? Money(declaration.Compilation) : Range(declaration);
        // The application names the values it declares, and the compiler says when one has the name of its type.
        var reason = members.Length == 0
            ? declaration.Kind switch
            {
                "DateRange" => "[DateRange]'s Kind is DateOnly or LocalDate",
                "TimeRange" => "[TimeRange]'s Kind is TimeOnly or LocalTime",
                _ => "a [ValueObject] holds at least one value: declare its values as init properties",
            }
            : !isDeclared && members.Any(z => z.Name == declaration.Type.Name) ? $"a [{declaration.Kind}] can't be named {declaration.Type.Name}, the name of one of its values"
            : null;
        if (reason is null) return members;
        declaration.NotValid(reason);
        return null;
    }

    private static EquatableArray<MemberInfo> Money(Compilation compilation) => new[]
    {
        Of("Amount", compilation.GetSpecialType(SpecialType.System_Decimal), compilation),
        Of("Currency", compilation.GetSpecialType(SpecialType.System_String), compilation),
    }.ToEquatableArray();

    // Two dates or two times; none for a kind that is neither.
    private static EquatableArray<MemberInfo> Range(DeclaredPrimitive declaration)
    {
        var isDate = declaration.Kind == "DateRange";
        var bound = PrimitiveKinds.DateKindValue(declaration.Setting("Kind", isDate ? 0 : 3), declaration.Compilation);
        return bound is { } && ( isDate ? bound.MetadataName is "DateOnly" or "LocalDate" : bound.MetadataName is "TimeOnly" or "LocalTime" )
            ? new[] { Of("Start", bound, declaration.Compilation), Of("End", bound, declaration.Compilation) }.ToEquatableArray()
            : EquatableArray<MemberInfo>.Empty;
    }

    private static EquatableArray<MemberInfo> Declared(DeclaredPrimitive declaration) =>
        declaration.Type.GetMembers()
                   .OfType<IPropertySymbol>()
                   .Where(static p => p is { IsStatic: false, IsIndexer: false, IsImplicitlyDeclared: false } && p.Name != "EqualityContract" && p.SetMethod is not null)
                   .Select(p => Of(p.Name, p.Type, declaration.Compilation))
                   .ToEquatableArray();

    private static MemberInfo Of(string name, ITypeSymbol memberType, Compilation compilation)
    {
        var isNullableValueType = memberType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };
        var underlying = isNullableValueType ? ( (INamedTypeSymbol)memberType ).TypeArguments[0] : memberType.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        var annotated = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
        );
        return new(
            name,
            memberType.ToDisplayString(annotated),
            ValueOf(memberType),
            PrimitiveReader.PrimitiveValueOf(memberType, compilation) is { } primitiveValue ? ValueTypeInfo.From(primitiveValue) : null,
            memberType.NullableAnnotation == NullableAnnotation.Annotated || isNullableValueType,
            memberType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            underlying.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            isNullableValueType,
            memberType.IsValueType,
            PrimitiveReader.IsSmartEnum(underlying, compilation)
        );
    }

    private static ValueTypeInfo? ValueOf(ITypeSymbol type)
    {
        var underlying = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        var info = ValueTypeInfo.From(underlying);
        return info.Category == ValueCategory.Other ? null : info;
    }
}
