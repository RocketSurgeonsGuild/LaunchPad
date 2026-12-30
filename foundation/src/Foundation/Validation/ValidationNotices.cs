namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a
///     request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a
///     GraphQL result.
/// </summary>
/// <remarks>
///     One for each request. A transport begins it (<see cref="Begin" />) before the request is handled, and the integration packages
///     register it scoped as the one of the request being handled (<see cref="Current" />), so a handler that runs in a scope of its own,
///     as a GraphQL resolver does, still adds to the notices its response is sent with.
/// </remarks>
[PublicAPI]
public sealed class ValidationNotices
{
    private static readonly AsyncLocal<ValidationNotices?> Ambient = new();
    private readonly List<ValidationFailure> _items = [];
    private bool _isComplete;
    private ValidationFailure? _more;

    /// <summary>
    ///     How many notices there are at most, and the sizes of what the transport answers with.
    /// </summary>
    public ValidationLimits Limits { get; private init; } = new();

    /// <summary>
    ///     The notices of the request being handled, if a transport began them.
    /// </summary>
    public static ValidationNotices? Current => Ambient.Value;

    /// <summary>
    ///     Begins the notices of a request: they are <see cref="Current" /> for everything the caller awaits from here on.
    /// </summary>
    /// <param name="limits">The application's limits: the defaults when null.</param>
    /// <returns>The notices, which the caller sends with the response.</returns>
    public static ValidationNotices Begin(ValidationLimits? limits = null)
    {
        var notices = new ValidationNotices { Limits = limits ?? new() };
        Ambient.Value = notices;
        return notices;
    }

    /// <summary>
    ///     Whether there is nothing to send.
    /// </summary>
    public bool IsEmpty
    {
        get
        {
            lock (_items)
            {
                return _items.Count == 0;
            }
        }
    }

    /// <summary>
    ///     The warnings and information so far.
    /// </summary>
    /// <returns>
    ///     A copy: more may be added while the request runs. Where there are more than <see cref="ValidationLimits.MaxFailures" /> it ends with an
    ///     entry that says so (<see cref="ValidationLimits.MoreFailures" />).
    /// </returns>
    public IReadOnlyList<ValidationFailure> ToList()
    {
        lock (_items)
        {
            return _more is null ? [.. _items] : [.. _items, _more];
        }
    }

    /// <summary>
    ///     Ends the notices: what is added from here on is dropped, as the response is on its way. A connection that stays open after its response
    ///     has begun, as a WebSocket does, would otherwise gather what nobody will read.
    /// </summary>
    /// <returns>The warnings and information, for the response.</returns>
    public IReadOnlyList<ValidationFailure> Complete()
    {
        lock (_items)
        {
            _isComplete = true;
            return ToList();
        }
    }

    /// <summary>
    ///     Adds what a result holds that is not an error, unless the notices are complete.
    /// </summary>
    /// <param name="result">The result of a validation.</param>
    public void Add(ValidationResult result)
    {
        lock (_items)
        {
            if (_isComplete) return;

            // Where the list that was cut has errors only, their answer says that there are more: nobody knows whether one is a warning.
            var hasNotices = result.Failures.Any(static z => z.Severity != ValidationSeverity.Error);
            foreach (var failure in result.Failures)
            {
                if (failure.Code == ValidationLimits.MoreFailures)
                {
                    if (hasNotices) _more ??= ValidationLimits.More(ValidationSeverity.Warning, failure.Message);
                }
                else if (failure.Severity == ValidationSeverity.Error)
                {
                    // The answer itself has the errors.
                }
                else if (_items.Count < Limits.MaxFailures)
                {
                    _items.Add(failure);
                }
                else
                {
                    _more ??= ValidationLimits.More(ValidationSeverity.Warning);
                }
            }
        }
    }
}
