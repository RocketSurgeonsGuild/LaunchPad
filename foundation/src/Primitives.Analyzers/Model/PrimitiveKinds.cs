using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>What the name of a primitive attribute says by itself: the shape of a kind, and the type of its value.</summary>
internal static class PrimitiveKinds
{
    /// <summary>The shape of a kind, or null for an attribute that is none.</summary>
    public static PrimitiveShape? ShapeOf(string kind) => kind switch
    {
        "StringPrimitive" or "Email" or "Phone" or "Url" or "Slug" or "CountryCode" or "LanguageCode" or "CurrencyCode" or "Username"
         or "PasswordHash" or "HexColor" or "IPAddress" or "MacAddress" or "IBAN" or "ISBN" or "VIN" => PrimitiveShape.String,
        "NumericPrimitive" or "Percentage" or "Latitude" or "Longitude" or "Age" or "Weight" or "Height" or "Distance" or "Temperature"
         or "Score" or "Quantity" or "Price" or "TaxRate" or "Discount" or "Rating" or "Month" or "Quarter" or "Week" or "FiscalYear" =>
            PrimitiveShape.Numeric,
        "DatePrimitive" or "BirthDate" or "ExpirationDate" or "BusinessDate" => PrimitiveShape.Date,
        "StrongId" => PrimitiveShape.StrongId,
        "SmartEnum" => PrimitiveShape.SmartEnum,
        "ValueObject" or "Money" or "DateRange" or "TimeRange" => PrimitiveShape.ValueObject,
        _ => null,
    };

    /// <summary>The number a numeric kind is: money and rates are decimal, what is counted an int, and what is measured a double.</summary>
    public static ITypeSymbol NumericKindValue(string kind, Compilation compilation) => compilation.GetSpecialType(
        kind switch
        {
            "Percentage" or "Price" or "TaxRate" or "Discount" or "Rating" => SpecialType.System_Decimal,
            "Age" or "Score" or "Quantity" or "Month" or "Quarter" or "Week" or "FiscalYear" => SpecialType.System_Int32,
            _ => SpecialType.System_Double,
        }
    );

    /// <summary>The type a <c>DatePrimitiveKind</c> names, those of NodaTime from 100 on.</summary>
    public static string DateKindName(int kind) => kind switch
    {
        0 => "DateOnly",
        2 => "DateTimeOffset",
        3 => "TimeOnly",
        100 => "Instant",
        101 => "OffsetDateTime",
        102 => "ZonedDateTime",
        103 => "LocalDate",
        104 => "LocalTime",
        105 => "LocalDateTime",
        106 => "Duration",
        107 => "Period",
        108 => "AnnualDate",
        109 => "YearMonth",
        110 => "Offset",
        _ => kind.ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>That type, or null where the project doesn't reference it.</summary>
    public static ITypeSymbol? DateKindValue(int kind, Compilation compilation) =>
        compilation.GetTypeByMetadataName(kind < 100 ? "System." + DateKindName(kind) : "NodaTime." + DateKindName(kind));
}
