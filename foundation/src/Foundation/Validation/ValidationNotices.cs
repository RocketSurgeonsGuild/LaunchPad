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

    /// <summary>
    ///     The notices of the request being handled, if a transport began them.
    /// </summary>
    public static ValidationNotices? Current => Ambient.Value;

    /// <summary>
    ///     Begins the notices of a request: they are <see cref="Current" /> for everything the caller awaits from here on.
    /// </summary>
    /// <returns>The notices, which the caller sends with the response.</returns>
    public static ValidationNotices Begin()
    {
        var notices = new ValidationNotices();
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
    /// <returns>A copy: more may be added while the request runs.</returns>
    public IReadOnlyList<ValidationFailure> ToList()
    {
        lock (_items)
        {
            return [.. _items,];
        }
    }

    /// <summary>
    ///     Adds what a result holds that is not an error.
    /// </summary>
    /// <param name="result">The result of a validation.</param>
    public void Add(ValidationResult result)
    {
        lock (_items)
        {
            foreach (var failure in result.Failures)
            {
                if (failure.Severity != ValidationSeverity.Error) _items.Add(failure);
            }
        }
    }
}
