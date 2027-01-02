namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>The member's type has rules, and they are deliberately not applied here.</summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class SkipValidationAttribute : Attribute;
