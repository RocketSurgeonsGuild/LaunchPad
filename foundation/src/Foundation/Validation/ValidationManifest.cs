namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator
///     writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.
/// </summary>
/// <param name="type">The type validated.</param>
/// <param name="members">Its members that have rules.</param>
[PublicAPI]
public sealed class ValidationManifest(Type type, params ValidatedMember[] members)
{
    /// <summary>
    ///     The type validated.
    /// </summary>
    public Type Type { get; } = type;

    /// <summary>
    ///     Its members that have rules.
    /// </summary>
    public IReadOnlyList<ValidatedMember> Members { get; } = members;
}
