using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

/// <summary>
///     Checks the application's <see cref="IdempotencyOptions" /> when it starts.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public sealed class IdempotencyOptionsJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);

        services
           .AddOptions<IdempotencyOptions>()
           .Validate(static options => IsTime(options.Expiration), Message(nameof(IdempotencyOptions.Expiration)))
           .Validate(static options => IsTime(options.InUseExpiration), Message(nameof(IdempotencyOptions.InUseExpiration)))
           .ValidateOnStart();
    }

    private static bool IsTime(TimeSpan time) => time > TimeSpan.Zero && time <= IdempotencyOptions.MaxTime;

    private static string Message(string name) => $"{nameof(IdempotencyOptions)}.{name} must be greater than 0 and {IdempotencyOptions.MaxTime.Days} days at most.";
}
