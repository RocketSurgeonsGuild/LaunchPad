namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Asks whether the entity tags a caller sent name the current version. A request takes them with an <c>[IfMatch]</c> member that is a list,
///     such as <c>IReadOnlyList&lt;long&gt;?</c>, because <c>If-Match</c> may name several versions and the change is allowed when any of them is
///     the current one.
/// </summary>
/// <example>
///     <code>
/// // Without a null check a request that names no version is refused.
/// if (request.IfMatch is { } tags &amp;&amp; !tags.ContainsEntityTag(rocket.Version)) return new PreconditionFailed();
///     </code>
/// </example>
[PublicAPI]
public static class EntityTags
{
    /// <summary>Whether the current version is among the entity tags.</summary>
    /// <param name="tags">The entity tags of the request.</param>
    /// <param name="current">The version there is now.</param>
    /// <typeparam name="T">The type of an entity tag.</typeparam>
    /// <returns><see langword="true" /> when one of them equals <paramref name="current" />; never for an empty list or none.</returns>
    public static bool ContainsEntityTag<T>(this IEnumerable<T>? tags, T current) =>
        tags is { } && current is { } && tags.Contains(current, EqualityComparer<T>.Default);

    /// <summary>Whether the current version, kept as bytes such as a row version, is among the entity tags.</summary>
    /// <param name="tags">The entity tags of the request.</param>
    /// <param name="current">The version there is now.</param>
    /// <returns><see langword="true" /> when one of them has the bytes of <paramref name="current" />; never for an empty list or none.</returns>
    public static bool ContainsEntityTag(this IEnumerable<byte[]>? tags, byte[]? current) =>
        tags is { } && current is { } && tags.Any(tag => tag is { } && tag.AsSpan().SequenceEqual(current));

    /// <summary>
    ///     Whether the current version, kept as text, is among the entity tags. The quotes and the weak prefix of an entity tag (<c>"abc"</c>,
    ///     <c>W/"abc"</c>) don't count on either side, as a caller without HTTP may send the text it read.
    /// </summary>
    /// <param name="tags">The entity tags of the request.</param>
    /// <param name="current">The version there is now.</param>
    /// <returns><see langword="true" /> when one of them has the text of <paramref name="current" />; never for an empty list or none.</returns>
    public static bool ContainsEntityTag(this IEnumerable<string>? tags, string? current) =>
        tags is { } && current is { } && tags.Any(tag => tag is { } && Opaque(tag).SequenceEqual(Opaque(current)));

    private static ReadOnlySpan<char> Opaque(string tag)
    {
        var text = tag.AsSpan();
        var quoted = text.StartsWith("W/\"", StringComparison.Ordinal) ? text[2..] : text;
        return quoted.Length > 1 && quoted[0] == '"' && quoted[^1] == '"' ? quoted[1..^1] : text;
    }
}
