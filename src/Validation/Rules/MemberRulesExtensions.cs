using System.Collections;
using System.Text.RegularExpressions;

namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The built-in rules of a member, as a <c>Validate</c> function declares them. They are never run: the generator reads each call and
///     writes a call to the <see cref="Rule" /> method its <see cref="ValidationRuleAttribute" /> names.
/// </summary>
[PublicAPI]
[SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "The generator reads the arguments.")]
public static class MemberRulesExtensions
{
    /// <summary>The member must not be <see langword="null" />.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.NotNull))]
    public static IMemberRules<T, TMember> NotNull<T, TMember>(this IMemberRules<T, TMember> rules) => rules;

    /// <summary>The member must be <see langword="null" />.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Null))]
    public static IMemberRules<T, TMember> Null<T, TMember>(this IMemberRules<T, TMember> rules) => rules;

    /// <summary>The member must not be <see langword="null" />, the default of its type, white space or a collection with no items.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.NotEmpty))]
    public static IMemberRules<T, TMember> NotEmpty<T, TMember>(this IMemberRules<T, TMember> rules) => rules;

    /// <summary>The member must be <see langword="null" />, the default of its type, white space or a collection with no items.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Empty))]
    public static IMemberRules<T, TMember> Empty<T, TMember>(this IMemberRules<T, TMember> rules) => rules;

    /// <summary>The member must not be the default of its type.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.NotDefault))]
    public static IMemberRules<T, TMember> NotDefault<T, TMember>(this IMemberRules<T, TMember> rules) => rules;

    /// <summary>The member must have the shape of an email address.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.EmailAddress))]
    public static IMemberRules<T, string?> EmailAddress<T>(this IMemberRules<T, string?> rules) => rules;

    /// <summary>The member must be an absolute <c>http</c> or <c>https</c> URL.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Url))]
    public static IMemberRules<T, string?> Url<T>(this IMemberRules<T, string?> rules) => rules;

    /// <summary>The string must have at least this many characters.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The length.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.MinLength))]
    public static IMemberRules<T, string?> MinLength<T>(this IMemberRules<T, string?> rules, int min) => rules;

    /// <summary>The collection must have at least this many items.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The length.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.MinLength))]
    public static IMemberRules<T, TMember> MinLength<T, TMember>(this IMemberRules<T, TMember> rules, int min)
        where TMember : IEnumerable? => rules;

    /// <summary>The string must have at most this many characters.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="max">The length.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.MaxLength))]
    public static IMemberRules<T, string?> MaxLength<T>(this IMemberRules<T, string?> rules, int max) => rules;

    /// <summary>The collection must have at most this many items.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="max">The length.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.MaxLength))]
    public static IMemberRules<T, TMember> MaxLength<T, TMember>(this IMemberRules<T, TMember> rules, int max)
        where TMember : IEnumerable? => rules;

    /// <summary>The string must have a number of characters between two bounds.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The least it may have.</param>
    /// <param name="max">The most it may have.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Length))]
    public static IMemberRules<T, string?> Length<T>(this IMemberRules<T, string?> rules, int min, int max) => rules;

    /// <summary>The collection must have a number of items between two bounds.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The least it may have.</param>
    /// <param name="max">The most it may have.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Length))]
    public static IMemberRules<T, TMember> Length<T, TMember>(this IMemberRules<T, TMember> rules, int min, int max)
        where TMember : IEnumerable? => rules;

    /// <summary>The string must match a regular expression.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="pattern">The pattern, a constant.</param>
    /// <param name="options">The pattern's options, a constant.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Matches))]
    public static IMemberRules<T, string?> Matches<T>(this IMemberRules<T, string?> rules, [StringSyntax(StringSyntaxAttribute.Regex)] string pattern, RegexOptions options = RegexOptions.None) => rules;

    /// <summary>The string must match a regular expression.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="pattern">The regular expression: a property or method the regular expression generator writes.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Matches))]
    public static IMemberRules<T, string?> Matches<T>(this IMemberRules<T, string?> rules, Regex pattern) => rules;

    /// <summary>The member must equal a value.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Equal))]
    public static IMemberRules<T, TMember> Equal<T, TMember>(this IMemberRules<T, TMember> rules, TMember other) => rules;

    /// <summary>The member must equal another value of the value being validated.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.Equal))]
    public static IMemberRules<T, TMember> Equal<T, TMember>(this IMemberRules<T, TMember> rules, Func<T, TMember> other) => rules;

    /// <summary>The member must not equal a value.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.NotEqual))]
    public static IMemberRules<T, TMember> NotEqual<T, TMember>(this IMemberRules<T, TMember> rules, TMember other) => rules;

    /// <summary>The member must not equal another value of the value being validated.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.NotEqual))]
    public static IMemberRules<T, TMember> NotEqual<T, TMember>(this IMemberRules<T, TMember> rules, Func<T, TMember> other) => rules;

    /// <summary>The member must be greater than a value.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThan))]
    public static IMemberRules<T, TMember> GreaterThan<T, TMember>(this IMemberRules<T, TMember> rules, TMember other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be greater than another value of the value being validated.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThan))]
    public static IMemberRules<T, TMember> GreaterThan<T, TMember>(this IMemberRules<T, TMember> rules, Func<T, TMember> other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be greater than a value, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThan))]
    public static IMemberRules<T, TMember?> GreaterThan<T, TMember>(this IMemberRules<T, TMember?> rules, TMember other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be greater than another value of the value being validated, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThan))]
    public static IMemberRules<T, TMember?> GreaterThan<T, TMember>(this IMemberRules<T, TMember?> rules, Func<T, TMember> other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be greater than or equal to a value.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThanOrEqualTo))]
    public static IMemberRules<T, TMember> GreaterThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember> rules, TMember other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be greater than or equal to another value of the value being validated.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThanOrEqualTo))]
    public static IMemberRules<T, TMember> GreaterThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember> rules, Func<T, TMember> other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be greater than or equal to a value, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThanOrEqualTo))]
    public static IMemberRules<T, TMember?> GreaterThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember?> rules, TMember other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be greater than or equal to another value of the value being validated, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.GreaterThanOrEqualTo))]
    public static IMemberRules<T, TMember?> GreaterThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember?> rules, Func<T, TMember> other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be less than a value.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThan))]
    public static IMemberRules<T, TMember> LessThan<T, TMember>(this IMemberRules<T, TMember> rules, TMember other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be less than another value of the value being validated.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThan))]
    public static IMemberRules<T, TMember> LessThan<T, TMember>(this IMemberRules<T, TMember> rules, Func<T, TMember> other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be less than a value, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThan))]
    public static IMemberRules<T, TMember?> LessThan<T, TMember>(this IMemberRules<T, TMember?> rules, TMember other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be less than another value of the value being validated, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThan))]
    public static IMemberRules<T, TMember?> LessThan<T, TMember>(this IMemberRules<T, TMember?> rules, Func<T, TMember> other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be less than or equal to a value.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThanOrEqualTo))]
    public static IMemberRules<T, TMember> LessThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember> rules, TMember other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be less than or equal to another value of the value being validated.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThanOrEqualTo))]
    public static IMemberRules<T, TMember> LessThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember> rules, Func<T, TMember> other)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be less than or equal to a value, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThanOrEqualTo))]
    public static IMemberRules<T, TMember?> LessThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember?> rules, TMember other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be less than or equal to another value of the value being validated, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="other">The value to compare with, from the value being validated.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.LessThanOrEqualTo))]
    public static IMemberRules<T, TMember?> LessThanOrEqualTo<T, TMember>(this IMemberRules<T, TMember?> rules, Func<T, TMember> other)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be between two values, either of which it may equal.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.InclusiveBetween))]
    public static IMemberRules<T, TMember> InclusiveBetween<T, TMember>(this IMemberRules<T, TMember> rules, TMember min, TMember max)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be between two values, either of which it may equal, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.InclusiveBetween))]
    public static IMemberRules<T, TMember?> InclusiveBetween<T, TMember>(this IMemberRules<T, TMember?> rules, TMember min, TMember max)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be between two values, neither of which it may equal.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.ExclusiveBetween))]
    public static IMemberRules<T, TMember> ExclusiveBetween<T, TMember>(this IMemberRules<T, TMember> rules, TMember min, TMember max)
        where TMember : IComparable<TMember>? => rules;

    /// <summary>The member must be between two values, neither of which it may equal, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.ExclusiveBetween))]
    public static IMemberRules<T, TMember?> ExclusiveBetween<T, TMember>(this IMemberRules<T, TMember?> rules, TMember min, TMember max)
        where TMember : struct, IComparable<TMember> => rules;

    /// <summary>The member must be a value its enumeration names.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.IsInEnum))]
    public static IMemberRules<T, TMember> IsInEnum<T, TMember>(this IMemberRules<T, TMember> rules)
        where TMember : struct, Enum => rules;

    /// <summary>The member must be a value its enumeration names, when it has one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.IsInEnum))]
    public static IMemberRules<T, TMember?> IsInEnum<T, TMember>(this IMemberRules<T, TMember?> rules)
        where TMember : struct, Enum => rules;

    /// <summary>The number must fit a precision and a scale.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="precision">The most digits it may have.</param>
    /// <param name="scale">The most of them that may follow the decimal point.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.PrecisionScale))]
    public static IMemberRules<T, decimal> PrecisionScale<T>(this IMemberRules<T, decimal> rules, int precision, int scale) => rules;

    /// <summary>The number must fit a precision and a scale, when there is one.</summary>
    /// <param name="rules">The rules of the member.</param>
    /// <param name="precision">The most digits it may have.</param>
    /// <param name="scale">The most of them that may follow the decimal point.</param>
    /// <returns>The rules of the member.</returns>
    [ValidationRule(typeof(Rule), nameof(Rule.PrecisionScale))]
    public static IMemberRules<T, decimal?> PrecisionScale<T>(this IMemberRules<T, decimal?> rules, int precision, int scale) => rules;
}
