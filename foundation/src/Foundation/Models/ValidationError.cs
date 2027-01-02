namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     One reason a request is not valid, as every transport tells its client: in the <c>Errors</c> of <see cref="Invalid" /> and
///     <see cref="UnprocessableEntity" />, by the path of the member it is about.
/// </summary>
/// <param name="Code">What is wrong, for a program: it stays the same whatever the message says. For a rule of a validator, the rule's code (<c>MaxLength</c>).</param>
/// <param name="Message">What is wrong, for a person.</param>
[PublicAPI]
public sealed record ValidationError(string Code, string Message)
{
    /// <summary>
    ///     The values of the message's placeholders as text, by name, for a client that writes the message itself. The value the client sent is not
    ///     among them, and one that is null is left out.
    /// </summary>
    public IReadOnlyDictionary<string, string> Arguments { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);
}
