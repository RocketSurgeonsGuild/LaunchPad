namespace Rocket.Surgery.LaunchPad.Validation.Rules;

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
