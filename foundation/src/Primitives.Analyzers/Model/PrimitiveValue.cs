using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>The value of a domain primitive.</summary>
/// <param name="Type">Its type; null for a value object, which has several.</param>
/// <param name="Info">What the generator knows of that type.</param>
/// <param name="Format">The format of the value in a schema.</param>
internal sealed record PrimitiveValue(ITypeSymbol? Type, ValueTypeInfo? Info, string? Format)
{
    /// <summary>The value a declaration has, or null, with a diagnostic, where its type can't be one.</summary>
    public static PrimitiveValue? Read(DeclaredPrimitive declaration)
    {
        if (declaration.Shape == PrimitiveShape.ValueObject) return new(null, null, null);
        if (TypeOf(declaration) is not { } type) return null;
        var info = ValueTypeInfo.From(type);
        return CanBe(declaration, type, info) ? new(type, info, FormatOf(declaration, info)) : null;
    }

    private static ITypeSymbol? TypeOf(DeclaredPrimitive declaration)
    {
        if (declaration.Shape == PrimitiveShape.String) return declaration.Compilation.GetSpecialType(SpecialType.System_String);
        return  declaration.Shape == PrimitiveShape.Date 
            ?  DateType(declaration) 
            :  declaration.Attribute.AttributeClass is { IsGenericType: true, TypeArguments: [var argument, ..] }
            ? argument
            : PrimitiveKinds.NumericKindValue(declaration.Kind, declaration.Compilation);
    }

    private static ITypeSymbol? DateType(DeclaredPrimitive declaration)
    {
        var kind = declaration.Setting("Kind", 0);
        if (PrimitiveKinds.DateKindValue(kind, declaration.Compilation) is not { } type)
        {
            declaration.NotSupported(PrimitiveKinds.DateKindName(kind), "the type is not referenced");
            return null;
        }

        if (declaration.Kind == "DatePrimitive" || type.MetadataName is "DateOnly" or "LocalDate") return type;
        declaration.NotValid($"[{declaration.Kind}] is a date: its Kind is DateOnly or LocalDate");
        return null;
    }

    private static bool CanBe(DeclaredPrimitive declaration, ITypeSymbol type, ValueTypeInfo info)
    {
        // Conditions, not a switch: dotnet format fills a switch over an enum with throwing arms (IDE0072).
        string? reason = null;
        if (declaration.Shape == PrimitiveShape.StrongId && !CanIdentify(type)) reason = "a strong ID is a Guid, int, long or string";
        else if (declaration.Shape != PrimitiveShape.SmartEnum && info.Category == ValueCategory.Other) reason = "the value must be a string, a number, a Guid, a date or time, or a NodaTime type";

        if (reason is null) return true;
        declaration.NotSupported(type.ToDisplayString(), reason);
        return false;
    }

    private static bool CanIdentify(ITypeSymbol type) =>
        type.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_String || type.MetadataName == "Guid";

    private static string? FormatOf(DeclaredPrimitive declaration, ValueTypeInfo info) => info switch
    {
        { IsNodaTime: true } => info.MetadataName switch
        {
            "Instant" or "OffsetDateTime" => "date-time",
            "LocalDate" => "date",
            "LocalTime" => "time",
            "Duration" or "Period" => "duration",
            _ => null,
        },
        { Category: ValueCategory.Guid } when declaration.Shape == PrimitiveShape.StrongId => "uuid",
        _ => declaration.Kind switch { "Email" => "email", "Url" => "uri", _ => null },
    };

    /// <summary>The version of the IDs a strong ID makes, or null, with a diagnostic, where there is no such version.</summary>
    public int? GuidVersion(DeclaredPrimitive declaration)
    {
        var version = declaration.Setting("GuidVersion", 7);
        if (declaration.Shape != PrimitiveShape.StrongId) return version;
        if (Info is { Category: ValueCategory.Guid })
        {
            if (version is 4 or 7) return version;
            declaration.NotValid($"GuidVersion is 4 or 7, not {version}");
            return null;
        }

        if (declaration.Setting("GuidVersion") is { IsNull: false }) declaration.NotValid("GuidVersion applies only to a strong ID of a Guid");
        return version;
    }
}
