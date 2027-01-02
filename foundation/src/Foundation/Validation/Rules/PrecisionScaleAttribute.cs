namespace Rocket.Surgery.LaunchPad.Validation.Rules;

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
