using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>
///     Reads the bounds of a number, date or time: those of a <c>[PrimitiveRange]</c>, else those of the kind, each written as an expression
///     of the value's type.
/// </summary>
internal static class RangeReader
{
    /// <summary>The bounds, or null where there are none.</summary>
    /// <param name="declaration">The domain primitive.</param>
    /// <param name="value">The type of the value the bounds are about.</param>
    /// <param name="rule">The rule that sets them.</param>
    public static RangeRule? Read(DeclaredPrimitive declaration, ValueTypeInfo value, AttributeData? rule)
    {
        var (min, max) = rule is null ? KindDefaults.Range(declaration.Kind, declaration.Attribute) : (null, null);
        string? minText = null, maxText = null;
        if (rule?.ConstructorArguments is [{ Value: string from }, { Value: string to }])
        {
            (minText, maxText) = (from, to);
        }
        else if (rule?.ConstructorArguments is [{ Value: { } low }, { Value: { } high }])
        {
            (min, max) = (Convert.ToDouble(low, CultureInfo.InvariantCulture), Convert.ToDouble(high, CultureInfo.InvariantCulture));
        }

        var minExclusive = rule is { } && DeclaredPrimitive.Named(rule, "MinExclusive") is { Value: true };
        var maxExclusive = rule is { } && DeclaredPrimitive.Named(rule, "MaxExclusive") is { Value: true };
        var minExpression = Expression(minText, min, value, true, minExclusive);
        var maxExpression = Expression(maxText, max, value, false, maxExclusive);
        return minExpression is null && maxExpression is null
            ? null
            : new(
                minExpression,
                maxExpression,
                minExpression is null ? null : minText ?? Text(min!.Value),
                maxExpression is null ? null : maxText ?? Text(max!.Value),
                minExclusive,
                maxExclusive,
                declaration.ErrorOf("RANGE", rule, rule is null)
            );
    }

    private static string? Expression(string? text, double? bound, ValueTypeInfo value, bool isMin, bool isExclusive) =>
        text is { } ? Parsed(text, value)
        : bound is { } number ? NumberLiteral.Bound(number, value, isMin, isExclusive)
        : null;

    // A bound of a type that has no literals is parsed when the application starts.
    private static string? Parsed(string text, ValueTypeInfo value)
    {
        var literal = PrimitiveReader.Literal(text);
        return value.NodaPattern is { } pattern
            ? $"{pattern}.Parse({literal}).Value"
            : value.IsParsable ? $"{value.Display}.Parse({literal}, global::System.Globalization.CultureInfo.InvariantCulture)" : null;
    }

    private static string Text(double bound) => bound.ToString("R", CultureInfo.InvariantCulture);
}

/// <summary>Writes a bound as a literal of the type of the value.</summary>
internal static class NumberLiteral
{
    // The limits of the numbers netstandard2.0 doesn't have, 2^127 for Int128: no double is nearer to it.
    private const double MaximumHalf = 65504;
    private const double MaximumInt128 = 170141183460469231731687303715884105728d;

    // Up to 2^53 a double has every whole number.
    private const double MaximumExact = 9007199254740992;

    /// <summary>
    ///     A bound written as a literal of the value's type, or null when the type has no such bound (it is past the type's range, or the
    ///     kind's "no limit" double.MaxValue).
    /// </summary>
    public static string? Bound(double bound, ValueTypeInfo value, bool isMin, bool isExclusive)
    {
        return double.IsNaN(bound) || double.IsInfinity(bound) || bound is double.MaxValue or double.MinValue
            ? null
            : value.MetadataName is "Double" or "Single" or "Decimal" or "Half" ? Fraction(bound, value, isMin)
            : value.IsNumber ? Whole(bound, value, isMin, isExclusive)
            : null;
    }

    private static string? Fraction(double bound, ValueTypeInfo value, bool isMin)
    {
        var text = bound.ToString("R", CultureInfo.InvariantCulture);
        return value.MetadataName switch
        {
            "Double" => text + "d",
            "Single" => bound is > float.MaxValue or < float.MinValue ? null : text + "f",
            "Decimal" => Math.Abs(bound) >= 7.9e28 ? null : text + "m",
            _ => ( isMin ? bound < -MaximumHalf : bound > MaximumHalf ) ? null : Cast(text, value),
        };
    }

    private static string? Whole(double bound, ValueTypeInfo value, bool isMin, bool isExclusive)
    {
        var (low, high) = Limits(value.MetadataName);
        // A bound past the type's own limit checks nothing, and neither does the limit itself unless it is left out. The highest number of 64
        // bits and more is no double: the nearest one is past it.
        if (isMin ? bound < low : bound > high || ( bound == high && high > MaximumExact )) return null;
        if (!isExclusive && bound == ( isMin ? low : high )) return null;
        // What is more than 1.5 is more than 1, and what is at least 1.5 is at least 2.
        var integral = isMin == isExclusive ? Math.Floor(bound) : Math.Ceiling(bound);
        return Cast(integral.ToString("R", CultureInfo.InvariantCulture), value);
    }

    private static (double Low, double High) Limits(string type) => type switch
    {
        "Byte" => (byte.MinValue, byte.MaxValue),
        "SByte" => (sbyte.MinValue, sbyte.MaxValue),
        "Int16" => (short.MinValue, short.MaxValue),
        "UInt16" => (ushort.MinValue, ushort.MaxValue),
        "Int32" => (int.MinValue, int.MaxValue),
        "UInt32" => (uint.MinValue, uint.MaxValue),
        "Int64" => (long.MinValue, long.MaxValue),
        "UInt64" => (ulong.MinValue, ulong.MaxValue),
        "Int128" => (-MaximumInt128, MaximumInt128),
        "UInt128" => (0, 2 * MaximumInt128),
        _ => (double.MinValue, double.MaxValue),
    };

    // C# reads (sbyte)-1 as a cast, and (global::System.Half)-1 as a subtraction from something named Half.
    private static string Cast(string number, ValueTypeInfo value) =>
        number[0] == '-' && value.Display.Contains("::") ? $"({value.Display})({number})" : $"({value.Display}){number}";
}
