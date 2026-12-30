namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The base of the attributes that put a rule on a member. Each has the name of the rule a <c>Validate</c> function declares with
///     <see cref="IMemberRules{T,TMember}" />, and checks the same thing. An application's own derive from it and carry a
///     <see cref="ValidationRuleAttribute" />.
/// </summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true)]
public abstract class RuleAttribute : Attribute
{
    /// <summary>
    ///     The message template of the rule's failures, in place of the rule's own.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    ///     The code of the rule's failures, in place of the rule's own.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>
    ///     How serious the rule's failures are.
    /// </summary>
    public ValidationSeverity Severity { get; init; }
}

/// <summary>
///     The base of the rules that compare the member with a constant, or with another member of the same value.
/// </summary>
[PublicAPI]
public abstract class ComparisonRuleAttribute : RuleAttribute
{
    /// <summary>
    ///     Compares with another member.
    /// </summary>
    protected ComparisonRuleAttribute() { }

    /// <summary>
    ///     Compares with a constant.
    /// </summary>
    /// <param name="value">The constant. A string is parsed as the member's type where that isn't a string: a date, a decimal.</param>
    protected ComparisonRuleAttribute(object value) => Value = value;

    /// <summary>
    ///     The constant the member is compared with.
    /// </summary>
    public object? Value { get; }

    /// <summary>
    ///     The name of the member this one is compared with, in place of a constant.
    /// </summary>
    public string? Member { get; init; }
}

/// <summary>
///     The member must not be <see langword="null" />.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotNull))]
public sealed class NotNullAttribute : RuleAttribute;

/// <summary>
///     The member must be <see langword="null" />.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Null))]
public sealed class NullAttribute : RuleAttribute;

/// <summary>
///     The member must not be <see langword="null" />, the default of its type, a string of white space or a collection with no items.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotEmpty))]
public sealed class NotEmptyAttribute : RuleAttribute;

/// <summary>
///     The member must be <see langword="null" />, the default of its type, a string of white space or a collection with no items.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Empty))]
public sealed class EmptyAttribute : RuleAttribute;

/// <summary>
///     The member must not be the default of its type.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotDefault))]
public sealed class NotDefaultAttribute : RuleAttribute;

/// <summary>
///     The member must have the shape of an email address.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.EmailAddress))]
public sealed class EmailAddressAttribute : RuleAttribute;

/// <summary>
///     The member must be an absolute <c>http</c> or <c>https</c> URL.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Url))]
public sealed class UrlAttribute : RuleAttribute;

/// <summary>
///     The member must be a value its enumeration names.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.IsInEnum))]
public sealed class IsInEnumAttribute : RuleAttribute;

/// <summary>
///     The member must equal a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Equal))]
public sealed class EqualAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public EqualAttribute() { }

    /// <inheritdoc />
    public EqualAttribute(object value) : base(value) { }
}

/// <summary>
///     The member must not equal a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotEqual))]
public sealed class NotEqualAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public NotEqualAttribute() { }

    /// <inheritdoc />
    public NotEqualAttribute(object value) : base(value) { }
}

/// <summary>
///     The member must be greater than a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.GreaterThan))]
public sealed class GreaterThanAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public GreaterThanAttribute() { }

    /// <inheritdoc />
    public GreaterThanAttribute(object value) : base(value) { }
}

/// <summary>
///     The member must be greater than or equal to a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.GreaterThanOrEqualTo))]
public sealed class GreaterThanOrEqualToAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public GreaterThanOrEqualToAttribute() { }

    /// <inheritdoc />
    public GreaterThanOrEqualToAttribute(object value) : base(value) { }
}

/// <summary>
///     The member must be less than a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.LessThan))]
public sealed class LessThanAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public LessThanAttribute() { }

    /// <inheritdoc />
    public LessThanAttribute(object value) : base(value) { }
}

/// <summary>
///     The member must be less than or equal to a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.LessThanOrEqualTo))]
public sealed class LessThanOrEqualToAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public LessThanOrEqualToAttribute() { }

    /// <inheritdoc />
    public LessThanOrEqualToAttribute(object value) : base(value) { }
}

/// <summary>
///     The member, a string or a collection, must have at least this many characters or items.
/// </summary>
/// <param name="min">The length.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.MinLength))]
public sealed class MinLengthAttribute(int min) : RuleAttribute
{
    /// <summary>
    ///     The length.
    /// </summary>
    public int Min { get; } = min;
}

/// <summary>
///     The member, a string or a collection, must have at most this many characters or items.
/// </summary>
/// <param name="max">The length.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.MaxLength))]
public sealed class MaxLengthAttribute(int max) : RuleAttribute
{
    /// <summary>
    ///     The length.
    /// </summary>
    public int Max { get; } = max;
}

/// <summary>
///     The member, a string or a collection, must have a number of characters or items between two bounds.
/// </summary>
/// <param name="min">The least it may have.</param>
/// <param name="max">The most it may have.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Length))]
public sealed class LengthAttribute(int min, int max) : RuleAttribute
{
    /// <summary>
    ///     The least it may have.
    /// </summary>
    public int Min { get; } = min;

    /// <summary>
    ///     The most it may have.
    /// </summary>
    public int Max { get; } = max;
}

/// <summary>
///     The member must be between two constants, either of which it may equal.
/// </summary>
/// <param name="min">The lower bound. A string is parsed as the member's type where that isn't a string.</param>
/// <param name="max">The upper bound.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.InclusiveBetween))]
public sealed class InclusiveBetweenAttribute(object min, object max) : RuleAttribute
{
    /// <summary>
    ///     The lower bound.
    /// </summary>
    public object Min { get; } = min;

    /// <summary>
    ///     The upper bound.
    /// </summary>
    public object Max { get; } = max;
}

/// <summary>
///     The member must be between two constants, neither of which it may equal.
/// </summary>
/// <param name="min">The lower bound. A string is parsed as the member's type where that isn't a string.</param>
/// <param name="max">The upper bound.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.ExclusiveBetween))]
public sealed class ExclusiveBetweenAttribute(object min, object max) : RuleAttribute
{
    /// <summary>
    ///     The lower bound.
    /// </summary>
    public object Min { get; } = min;

    /// <summary>
    ///     The upper bound.
    /// </summary>
    public object Max { get; } = max;
}

/// <summary>
///     The member, a string, must match a regular expression.
/// </summary>
/// <param name="pattern">The pattern. The validator holds it as a <see cref="System.Text.RegularExpressions.Regex" />, interpreted: a pattern in an attribute is out of the regular expression generator's reach.</param>
/// <remarks>
///     The pattern is checked the way the published documents state it, as an ECMA-262 expression: <c>\d</c> is 0 to 9, and <c>$</c> is the end of
///     the value only. One ECMA-262 can't express is left out of them (LPAD3113).
/// </remarks>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.MatchesInTime))]
public sealed class MatchesAttribute([StringSyntax(StringSyntaxAttribute.Regex)] string pattern)
    : RuleAttribute
{
    /// <summary>
    ///     The pattern.
    /// </summary>
    public string Pattern { get; } = pattern;

    /// <summary>
    ///     The pattern's options.
    /// </summary>
    public System.Text.RegularExpressions.RegexOptions Options { get; init; }
}

/// <summary>
///     The member, a decimal, must fit a precision and a scale.
/// </summary>
/// <param name="precision">The most digits it may have.</param>
/// <param name="scale">The most of them that may follow the decimal point.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.PrecisionScale))]
public sealed class PrecisionScaleAttribute(int precision, int scale) : RuleAttribute
{
    /// <summary>
    ///     The most digits it may have.
    /// </summary>
    public int Precision { get; } = precision;

    /// <summary>
    ///     The most of them that may follow the decimal point.
    /// </summary>
    public int Scale { get; } = scale;
}

/// <summary>
///     The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and
///     returns <see cref="bool" />, or a <c>ValueTask&lt;bool&gt;</c> for an asynchronous rule.
/// </summary>
/// <param name="method">The method's name: <c>nameof(IsAssigned)</c>.</param>
[PublicAPI]
public sealed class MustAttribute(string method) : RuleAttribute
{
    /// <summary>
    ///     The method's name.
    /// </summary>
    public string Method { get; } = method;
}

/// <summary>
///     The member is validated with the validator of its own type (a collection item by item), and its failures are put under the member.
/// </summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidateNestedAttribute : Attribute;

/// <summary>
///     The member is validated with a validator named here, in place of the one of its own type.
/// </summary>
/// <typeparam name="TValidator">The validator.</typeparam>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidateWithAttribute<TValidator> : Attribute;

/// <summary>The member's type has rules, and they are deliberately not applied here.</summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class SkipValidationAttribute : Attribute;

/// <summary>
///     The type is validated: the rule attributes of its members (LaunchPad's, and the <c>System.ComponentModel.DataAnnotations</c> ones)
///     are rules, and it gets a validator from them.
/// </summary>
/// <remarks>
///     Without it the attributes of a type's members are not read, so the <c>System.ComponentModel.DataAnnotations</c> attributes of an
///     Entity Framework entity or of a generated API client stay what they were written as. A class that derives from one that says
///     <c>[Validate]</c> is validated too. A <c>Validate</c> function and a class validator need no marker: they declare rules for a type
///     whether or not it says <c>[Validate]</c>.
/// </remarks>
[PublicAPI]
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public sealed class ValidateAttribute : Attribute;
