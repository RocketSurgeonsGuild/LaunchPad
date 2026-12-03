namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     How serious a <see cref="ValidationFailure" /> is. Only <see cref="Error" /> makes a value invalid.
/// </summary>
[PublicAPI]
public enum ValidationSeverity
{
    /// <summary>
    ///     The value is invalid.
    /// </summary>
    Error = 0,

    /// <summary>
    ///     The value is valid, and the caller should be told something about it.
    /// </summary>
    Warning = 1,

    /// <summary>
    ///     The value is valid, and there is something to say about it.
    /// </summary>
    Info = 2,
}
