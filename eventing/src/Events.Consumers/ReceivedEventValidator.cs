using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The validator of every received request: it validates the event with the event's own validator. An event without one is valid.
/// </summary>
internal sealed class ReceivedEventValidator<TRequest, TEvent>(IValidator<TEvent>? validator = null) : IValidator<TRequest>
    where TRequest : Received<TEvent>
    where TEvent : notnull
{
    public ValueTask<ValidationResult> ValidateAsync(TRequest value, CancellationToken cancellationToken) =>
        validator is null ? new(ValidationResult.Valid) : validator.ValidateAsync(value.Event, cancellationToken);
}
