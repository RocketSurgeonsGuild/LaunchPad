namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member is validated with a validator named here, in place of the one of its own type.
/// </summary>
/// <typeparam name="TValidator">The validator.</typeparam>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidateWithAttribute<TValidator> : Attribute;
