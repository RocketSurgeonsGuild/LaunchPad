using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>
///     Foundation's <c>[Deprecated]</c> on a request, or on a type it is nested in: the dates of its deprecated operation. The generators read
///     it only when it is valid; <see cref="DeprecatedAnalyzer" /> reports it where it isn't.
/// </summary>
internal static class DeprecatedDates
{
    public const string Attribute = "Rocket.Surgery.LaunchPad.Foundation.DeprecatedAttribute";

    /// <summary>The format of each date: a day, read as midnight UTC.</summary>
    public const string Format = "yyyy-MM-dd";

    /// <summary>The <c>[Deprecated]</c> on a type or the nearest type it is nested in, and the type that carries it.</summary>
    public static (AttributeData Attribute, INamedTypeSymbol Type)? Find(INamedTypeSymbol request)
    {
        for (var type = request; type is { }; type = type.ContainingType)
        {
            if (type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(Attribute)) is { } deprecated) return (deprecated, type);
        }

        return null;
    }

    /// <summary>The date, sunset and link of a <c>[Deprecated]</c>, as written.</summary>
    public static (string? Date, string? Sunset, string? Link) Values(AttributeData attribute) =>
    (
        attribute.ConstructorArguments.FirstOrDefault().Value as string,
        attribute.NamedArguments.FirstOrDefault(n => n.Key == "Sunset").Value.Value as string,
        attribute.NamedArguments.FirstOrDefault(n => n.Key == "Link").Value.Value as string
    );

    /// <summary>A day in <see cref="Format" />, or null when it isn't one.</summary>
    public static DateTime? Day(string? text) =>
        text is { } && DateTime.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var day)
            ? day
            : null;

    /// <summary>
    ///     What is wrong with the dates, as the end of LPAD1053's message, or null when the date is a day and the sunset, if any, is a day that
    ///     doesn't come before it.
    /// </summary>
    public static string? Problem(string? date, string? sunset)
    {
        return  Day(date) is not { } deprecated 
            ?  $"its date '{date}' is not a day in the form {Format}" 
            :  sunset is null
            ? null
            : Day(sunset) is not { } ends
            ? $"its Sunset '{sunset}' is not a day in the form {Format}"
            : ends < deprecated ? $"its Sunset {sunset} comes before its date {date}" : null;
    }
}
