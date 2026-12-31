namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Whose idempotency key it is, as an <see cref="IIdempotencyScope" /> answers it: a caller with a name of its own, nobody
///     (<see cref="Anonymous" />), or a caller that can't be told from another (<see cref="Unknown" />), whose request fails.
/// </summary>
/// <remarks>The default value is <see cref="Unknown" />, so what a scope forgets to say never lets two callers share a stored response.</remarks>
[PublicAPI]
public readonly record struct IdempotencyCaller
{
    private readonly bool _isAnonymous;

    private IdempotencyCaller(string? name, bool isAnonymous) => (Name, _isAnonymous) = (name, isAnonymous);

    /// <summary>
    ///     There is a caller, and nothing tells it from others, so that it could get the response stored for one of them: a request with a key fails.
    /// </summary>
    public static IdempotencyCaller Unknown => default;

    /// <summary>There is no caller, such as in a request nobody signed in for: the key belongs to the operation, and everyone without a name shares it.</summary>
    public static IdempotencyCaller Anonymous => new(null, true);

    /// <summary>What tells the caller from every other one, or null when nothing does or there is none.</summary>
    public string? Name { get; }

    /// <summary>Whether there is a caller that can't be told from others.</summary>
    public bool IsUnknown => Name is null && !_isAnonymous;

    /// <summary>A caller by what tells it from every other one: the ID of a user, of a tenant or of a client application.</summary>
    /// <param name="name">The name. Without one, null or blank, the caller is <see cref="Unknown" />, and so is one that isn't valid Unicode text, as stores write such names alike.</param>
    /// <returns>The caller.</returns>
    public static IdempotencyCaller Named(string? name) => string.IsNullOrWhiteSpace(name) || IdempotencyKeys.IsBroken(name) ? Unknown : new(name, false);

    // Whatever is written to a log says who the caller is no more than this.
    /// <inheritdoc />
    public override string ToString() => IsUnknown ? nameof(Unknown) : _isAnonymous ? nameof(Anonymous) : nameof(Named);
}
