namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     The time <see cref="ValidationLimits.Begin" /> applies the limits for. Dispose it in the method that began them.
/// </summary>
[PublicAPI]
public readonly struct ValidationLimitsScope : IDisposable
{
    private readonly ValidationLimits.Scope? _scope;

    internal ValidationLimitsScope(ValidationLimits.Scope scope) => _scope = scope;

    /// <inheritdoc />
    public void Dispose() => _scope?.End();
}
