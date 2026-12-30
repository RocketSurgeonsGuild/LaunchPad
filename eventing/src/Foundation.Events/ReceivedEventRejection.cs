using System.ComponentModel;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Makes the <see cref="Reject" /> of a received event that doesn't meet its rules, where an operation's response has an
///     <see cref="UnprocessableEntity" /> case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ReceivedEventRejection : IUnprocessableEntityResult<Outcome>
{
    /// <inheritdoc />
    public Outcome Create(UnprocessableEntity problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        return new Reject(RejectReasons.Invalid)
        {
            Description = string.Join("; ", problem.Errors.Select(error => error.Key.Length == 0 ? string.Join(' ', error.Value) : $"{error.Key}: {string.Join(' ', error.Value)}")),
        };
    }
}
