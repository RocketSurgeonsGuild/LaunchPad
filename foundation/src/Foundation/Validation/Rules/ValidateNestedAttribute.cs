namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member is validated with the validator of its own type (a collection item by item), and its failures are put under the member.
/// </summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidateNestedAttribute : Attribute;
