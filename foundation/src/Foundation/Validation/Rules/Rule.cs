using System.Collections;
using System.ComponentModel;
using System.Text.RegularExpressions;

namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The checks of the built-in rules. The generated validators call them; each returns whether the value meets the rule.
/// </summary>
/// <remarks>
///     Except for <see cref="NotNull{T}" />, <see cref="NotEmpty(string)" /> and <see cref="NotEmpty{T}" />, a rule has nothing to say about a
///     value that is <see langword="null" />: it passes, and whether the value may be null is a rule of its own.
/// </remarks>
[PublicAPI]
public static class Rule
{
    /// <summary>The value is not <see langword="null" />.</summary>
    [RuleDefaults("NotNull", "{Name} is required")]
    public static bool NotNull<T>(T value) => value is not null;

    /// <summary>The value is <see langword="null" />.</summary>
    [RuleDefaults("Null", "{Name} must not be set")]
    public static bool Null<T>(T value) => value is null;

    /// <summary>The string is not <see langword="null" />, empty or white space.</summary>
    [RuleDefaults("NotEmpty", "{Name} must not be empty")]
    public static bool NotEmpty(string? value) => !string.IsNullOrWhiteSpace(value);

    /// <summary>The value is not <see langword="null" />, not the default of its type, and not a collection with no items.</summary>
    [RuleDefaults("NotEmpty", "{Name} must not be empty")]
    public static bool NotEmpty<T>(T value) => value switch
    {
        null => false,
        string text => !string.IsNullOrWhiteSpace(text),
        IEnumerable e => Count(e, 1) > 0,
        _ => !EqualityComparer<T>.Default.Equals(value, default!),
    };

    /// <summary>The string is <see langword="null" />, empty or white space.</summary>
    [RuleDefaults("Empty", "{Name} must be empty")]
    public static bool Empty(string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>The value is <see langword="null" />, the default of its type, or a collection with no items.</summary>
    [RuleDefaults("Empty", "{Name} must be empty")]
    public static bool Empty<T>(T value) => !NotEmpty(value);

    /// <summary>The value is not the default of its type: an id that was never assigned, a date that was never set.</summary>
    [RuleDefaults("NotDefault", "{Name} must be set")]
    public static bool NotDefault<T>(T value) => !EqualityComparer<T>.Default.Equals(value, default!);

    /// <summary>The string has at least <paramref name="min" /> characters.</summary>
    [RuleDefaults("MinLength", "{Name} must be at least {Min} characters long")]
    public static bool MinLength(string? value, int min) => value is null || value.Length >= min;

    /// <summary>The collection has at least <paramref name="min" /> items.</summary>
    [RuleDefaults("MinLength", "{Name} must have at least {Min} items")]
    public static bool MinLength<T>(T value, int min)
        where T : IEnumerable? => value is null || Count(value, min) >= min;

    /// <summary>The string has at most <paramref name="max" /> characters.</summary>
    [RuleDefaults("MaxLength", "{Name} must be at most {Max} characters long")]
    public static bool MaxLength(string? value, int max) => value is null || value.Length <= max;

    /// <summary>The collection has at most <paramref name="max" /> items.</summary>
    [RuleDefaults("MaxLength", "{Name} must have at most {Max} items")]
    public static bool MaxLength<T>(T value, int max)
        where T : IEnumerable? => value is null || Count(value, Past(max)) <= max;

    /// <summary>The string has between <paramref name="min" /> and <paramref name="max" /> characters.</summary>
    [RuleDefaults("Length", "{Name} must be between {Min} and {Max} characters long")]
    public static bool Length(string? value, int min, int max) => value is null || ( value.Length >= min && value.Length <= max );

    /// <summary>The collection has between <paramref name="min" /> and <paramref name="max" /> items.</summary>
    [RuleDefaults("Length", "{Name} must have between {Min} and {Max} items")]
    public static bool Length<T>(T value, int min, int max)
        where T : IEnumerable? => value is null || Count(value, Past(max)) is var count && count >= min && count <= max;

    /// <summary>The value equals <paramref name="other" />.</summary>
    [RuleDefaults("Equal", "{Name} must be equal to {Other}")]
    public static bool Equal<T>(T value, T other) => value is null || EqualityComparer<T>.Default.Equals(value, other);

    /// <summary>The value does not equal <paramref name="other" />.</summary>
    [RuleDefaults("NotEqual", "{Name} must not be equal to {Other}")]
    public static bool NotEqual<T>(T value, T other) => value is null || !EqualityComparer<T>.Default.Equals(value, other);

    /// <summary>The value is greater than <paramref name="other" />.</summary>
    [RuleDefaults("GreaterThan", "{Name} must be greater than {Other}")]
    public static bool GreaterThan<T>(T value, T other)
        where T : IComparable<T>? => value is null || value.CompareTo(other) > 0;

    /// <inheritdoc cref="GreaterThan{T}(T,T)" />
    [RuleDefaults("GreaterThan", "{Name} must be greater than {Other}")]
    public static bool GreaterThan<T>(T? value, T other)
        where T : struct, IComparable<T> => value is not { } actual || actual.CompareTo(other) > 0;

    /// <summary>The value is greater than or equal to <paramref name="other" />.</summary>
    [RuleDefaults("GreaterThanOrEqualTo", "{Name} must be greater than or equal to {Other}")]
    public static bool GreaterThanOrEqualTo<T>(T value, T other)
        where T : IComparable<T>? => value is null || value.CompareTo(other) >= 0;

    /// <inheritdoc cref="GreaterThanOrEqualTo{T}(T,T)" />
    [RuleDefaults("GreaterThanOrEqualTo", "{Name} must be greater than or equal to {Other}")]
    public static bool GreaterThanOrEqualTo<T>(T? value, T other)
        where T : struct, IComparable<T> => value is not { } actual || actual.CompareTo(other) >= 0;

    /// <summary>The value is less than <paramref name="other" />.</summary>
    [RuleDefaults("LessThan", "{Name} must be less than {Other}")]
    public static bool LessThan<T>(T value, T other)
        where T : IComparable<T>? => value is null || value.CompareTo(other) < 0;

    /// <inheritdoc cref="LessThan{T}(T,T)" />
    [RuleDefaults("LessThan", "{Name} must be less than {Other}")]
    public static bool LessThan<T>(T? value, T other)
        where T : struct, IComparable<T> => value is not { } actual || actual.CompareTo(other) < 0;

    /// <summary>The value is less than or equal to <paramref name="other" />.</summary>
    [RuleDefaults("LessThanOrEqualTo", "{Name} must be less than or equal to {Other}")]
    public static bool LessThanOrEqualTo<T>(T value, T other)
        where T : IComparable<T>? => value is null || value.CompareTo(other) <= 0;

    /// <inheritdoc cref="LessThanOrEqualTo{T}(T,T)" />
    [RuleDefaults("LessThanOrEqualTo", "{Name} must be less than or equal to {Other}")]
    public static bool LessThanOrEqualTo<T>(T? value, T other)
        where T : struct, IComparable<T> => value is not { } actual || actual.CompareTo(other) <= 0;

    /// <summary>The value is between <paramref name="min" /> and <paramref name="max" />, either of which it may equal.</summary>
    [RuleDefaults("InclusiveBetween", "{Name} must be between {Min} and {Max}")]
    public static bool InclusiveBetween<T>(T value, T min, T max)
        where T : IComparable<T>? => value is null || ( value.CompareTo(min) >= 0 && value.CompareTo(max) <= 0 );

    /// <inheritdoc cref="InclusiveBetween{T}(T,T,T)" />
    [RuleDefaults("InclusiveBetween", "{Name} must be between {Min} and {Max}")]
    public static bool InclusiveBetween<T>(T? value, T min, T max)
        where T : struct, IComparable<T> => value is not { } actual || ( actual.CompareTo(min) >= 0 && actual.CompareTo(max) <= 0 );

    /// <summary>The value is between <paramref name="min" /> and <paramref name="max" />, neither of which it may equal.</summary>
    [RuleDefaults("ExclusiveBetween", "{Name} must be greater than {Min} and less than {Max}")]
    public static bool ExclusiveBetween<T>(T value, T min, T max)
        where T : IComparable<T>? => value is null || ( value.CompareTo(min) > 0 && value.CompareTo(max) < 0 );

    /// <inheritdoc cref="ExclusiveBetween{T}(T,T,T)" />
    [RuleDefaults("ExclusiveBetween", "{Name} must be greater than {Min} and less than {Max}")]
    public static bool ExclusiveBetween<T>(T? value, T min, T max)
        where T : struct, IComparable<T> => value is not { } actual || ( actual.CompareTo(min) > 0 && actual.CompareTo(max) < 0 );

    /// <summary>
    ///     The string matches a regular expression.
    /// </summary>
    /// <exception cref="RegexMatchTimeoutException">
    ///     The pattern takes longer than it may (<see cref="ValidationLimits.MaxPatternTime" />), so nothing is known about the string.
    /// </exception>
    public static bool Matches(string? value, Regex pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return value is null
         || ( ValidationLimits.IsMatch(pattern, value) ?? throw new RegexMatchTimeoutException(value, pattern.ToString(), ValidationLimits.Current.MaxPatternTime) );
    }

    /// <summary>
    ///     The check of the <c>Matches</c> rule: a pattern that takes longer than it may (<see cref="ValidationLimits.MaxPatternTime" />) has failed.
    ///     An answer of <see langword="false" /> can so mean that nothing is known. In your own code use <see cref="Matches" />, which throws then.
    /// </summary>
    [RuleDefaults("Matches", "{Name} is not in the expected format")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool MatchesInTime(string? value, Regex pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return value is null || ValidationLimits.IsMatch(pattern, value) is true;
    }

    /// <summary>The string has the shape of an email address: one <c>@</c>, with something on both sides of it.</summary>
    [RuleDefaults("EmailAddress", "{Name} is not a valid email address")]
    public static bool EmailAddress(string? value)
    {
        if (value is null) return true;
        var at = value.IndexOf('@');
        return at > 0 && at < value.Length - 1 && at == value.LastIndexOf('@') && !value.AsSpan().ContainsAny(' ', '\r', '\n');
    }

    /// <summary>The string is an absolute <c>http</c> or <c>https</c> URL.</summary>
    [RuleDefaults("Url", "{Name} is not a valid URL")]
    public static bool Url(string? value) =>
        value is null || ( Uri.TryCreate(value, UriKind.Absolute, out var uri) && ( uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps ) );

    /// <summary>The value is one the enumeration names.</summary>
    [RuleDefaults("IsInEnum", "{Name} has a value that is not allowed")]
    public static bool IsInEnum<T>(T value)
        where T : struct, Enum => Enum.IsDefined(value);

    /// <inheritdoc cref="IsInEnum{T}(T)" />
    [RuleDefaults("IsInEnum", "{Name} has a value that is not allowed")]
    public static bool IsInEnum<T>(T? value)
        where T : struct, Enum => value is not { } actual || Enum.IsDefined(actual);

    /// <summary>
    ///     The number has at most <paramref name="precision" /> digits, at most <paramref name="scale" /> of them after the decimal point.
    ///     Trailing zeros count as they are written.
    /// </summary>
    [RuleDefaults("PrecisionScale", "{Name} must have at most {Precision} digits, {Scale} of them decimals")]
    public static bool PrecisionScale(decimal value, int precision, int scale)
    {
        Span<int> bits = stackalloc int[4];
        decimal.GetBits(value, bits);
        var unscaled = ( new System.Numerics.BigInteger((uint)bits[2]) << 64 ) | ( (ulong)(uint)bits[1] << 32 ) | (uint)bits[0];
        var actualScale = value.Scale;
        var digits = unscaled.IsZero ? 0 : unscaled.ToString(System.Globalization.CultureInfo.InvariantCulture).Length;
        var integerDigits = Math.Max(digits - actualScale, 0);
        return actualScale <= scale && integerDigits <= precision - scale;
    }

    /// <inheritdoc cref="PrecisionScale(decimal,int,int)" />
    [RuleDefaults("PrecisionScale", "{Name} must have at most {Precision} digits, {Scale} of them decimals")]
    public static bool PrecisionScale(decimal? value, int precision, int scale) => value is not { } actual || PrecisionScale(actual, precision, scale);

    // One item more than there may be, where there can be more.
    private static int Past(int max) => max == int.MaxValue ? max : max + 1;

    // The number of items, counted no further than the limit: a rule never needs to know how far past its bound a sequence goes.
    private static int Count(IEnumerable value, int limit)
    {
        switch (value)
        {
            case string text:
                return text.Length;
            case ICollection collection:
                try
                {
                    return collection.Count;
                }
                catch (InvalidOperationException)
                {
                    // A default ImmutableArray has no count.
                    return 0;
                }

            default:
                break;
        }

        var count = 0;
        var enumerator = value.GetEnumerator();
        try
        {
            while (count < limit && enumerator.MoveNext())
            {
                count++;
            }
        }
        finally
        {
            ( enumerator as IDisposable )?.Dispose();
        }

        return count;
    }
}
