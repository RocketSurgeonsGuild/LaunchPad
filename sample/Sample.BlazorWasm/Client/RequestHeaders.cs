namespace Sample.BlazorWasm.Client;

/// <summary>
///     The headers <see cref="IRocketsClient" /> sends besides the body: Refitter makes each header an operation lists a parameter of its own,
///     and Refit leaves out a header whose value is null.
/// </summary>
internal static class RequestHeaders
{
    /// <summary>A header the page doesn't send, such as <c>If-None-Match</c>: the browser's own cache asks with it.</summary>
    public static string None => null!;

    /// <summary>
    ///     The <c>If-Match</c> header of a change to what was read at <paramref name="version" />: the change answers 412 when it was changed
    ///     since. None for a page that read no version, which changes whatever is there.
    /// </summary>
    public static string IfMatch(Guid? version) => version is { } value ? $"\"{value}\"" : None;

    /// <summary>A new <c>Idempotency-Key</c>: a form keeps one for as long as it is shown, so a form submitted twice is created once.</summary>
    public static string NewIdempotencyKey() => Guid.NewGuid().ToString();
}
