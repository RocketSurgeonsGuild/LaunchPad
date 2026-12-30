using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

/// <summary>
///     Checks the application's <see cref="ValidationLimits" /> when it starts.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public sealed class ValidationLimitsJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);

        services
           .AddOptions<ValidationLimits>()
           .Validate(static limits => limits.MaxFailures > 0, $"{nameof(ValidationLimits)}.{nameof(ValidationLimits.MaxFailures)} must be greater than 0.")
           .Validate(
                static limits => limits.MaxPatternTime > TimeSpan.Zero && limits.MaxPatternTime.TotalMilliseconds < int.MaxValue,
                $"{nameof(ValidationLimits)}.{nameof(ValidationLimits.MaxPatternTime)} must be greater than 0 and less than {TimeSpan.FromMilliseconds(int.MaxValue).Days} days."
            )
           .Validate(static limits => IsSize(limits.MaxNoticesSize), Message(nameof(ValidationLimits.MaxNoticesSize)))
           .Validate(static limits => IsSize(limits.MaxFailuresSize), Message(nameof(ValidationLimits.MaxFailuresSize)))
           .Validate(static limits => IsSize(limits.MaxDetailSize), Message(nameof(ValidationLimits.MaxDetailSize)))
           .ValidateOnStart();
    }

    private static bool IsSize(int size) => size is >= ValidationLimits.MinSize and <= ValidationLimits.MaxSize;

    private static string Message(string name) => $"{nameof(ValidationLimits)}.{name} must be between {ValidationLimits.MinSize} and {ValidationLimits.MaxSize} bytes.";
}
