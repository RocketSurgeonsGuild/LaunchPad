namespace Sample.BlazorWasm.Client;

/// <summary>
///     The headers <see cref="IRocketsClient" /> sends besides the body: Refitter makes each header an operation lists an argument of its
///     own, optional where the operation doesn't require it, and Refit leaves out a header whose value is null.
/// </summary>
internal static class RequestHeaders
{
    /// <summary>
    ///     The <c>If-Match</c> header of a change to what was read at <paramref name="version" />: the change answers 412 when it was changed
    ///     since. None for a page that read no version, which changes whatever is there.
    /// </summary>
    public static string? IfMatch(Guid? version) => version is { } value ? $"\"{value}\"" : null;

    /// <summary>A new <c>Idempotency-Key</c>: a form keeps one for as long as it is shown, so a form submitted twice is created once.</summary>
    public static string NewIdempotencyKey() => Guid.NewGuid().ToString();
}
