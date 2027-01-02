namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>Validates the members of one object.</summary>
internal abstract class ValidatedMembers
{
    public abstract bool TryValidate(string member, out ValidationResult result);
    public abstract ValueTask<ValidationResult> ValidateAsync(string member, CancellationToken cancellationToken);
}
