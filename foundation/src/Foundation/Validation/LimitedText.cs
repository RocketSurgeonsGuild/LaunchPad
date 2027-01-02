using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Lists of failures that go where only so much fits: a header, a trailer, the detail of a status. A list that is too long loses the
///     entries that don't fit, never a part of one, and ends with the entry that says so.
/// </summary>
internal static class LimitedText
{
    private const string Ellipsis = "...";

    /// <summary>
    ///     A JSON array of at most <paramref name="maxSize" /> bytes.
    /// </summary>
    /// <param name="items">What to list, and whether it is the entry that says that there is more.</param>
    /// <param name="write">Writes an item as an object.</param>
    /// <param name="more">The entry for a list that has none.</param>
    /// <param name="maxSize">The most bytes there may be.</param>
    public static byte[] Json<T>(IEnumerable<(T Item, bool IsMore)> items, Action<Utf8JsonWriter, T> write, T more, int maxSize)
    {
        var list = Fit([.. items.Select(z => (ToJson(z.Item, write), z.IsMore))], () => ToJson(more, write), 2, maxSize, static z => z.Length);
        var buffer = new ArrayBufferWriter<byte>();
        buffer.Write("["u8);
        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0) buffer.Write(","u8);
            buffer.Write(list[i]);
        }

        buffer.Write("]"u8);
        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>
    ///     A text and lines after it that take at most <paramref name="maxSize" /> bytes as gRPC sends them: percent-encoded.
    /// </summary>
    /// <param name="text">The text, which is shortened to half of the size where not everything fits, or to all of it with no lines.</param>
    /// <param name="lines">The lines, and whether one is the entry that says that there is more.</param>
    /// <param name="more">The line for a list that has none.</param>
    /// <param name="maxSize">The most bytes there may be.</param>
    /// <returns>The text, or <see langword="null" /> where there is nothing.</returns>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? Lines(string? text, IReadOnlyList<(string Line, bool IsMore)> lines, string more, int maxSize)
    {
        if (lines.Count == 0) return text is null ? null : Shorten(text, maxSize);
        var newLine = Encoded("\n");
        var used = 0;
        if (text is { })
        {
            if (Encoded(text) + lines.Sum(z => newLine + Encoded(z.Line)) > maxSize) text = Shorten(text, maxSize / 2);
            used = Encoded(text) + newLine;
        }

        var list = Fit(lines, () => more, used, maxSize, Encoded, newLine);
        return string.Join('\n', text is null ? list : [text, .. list]);
    }

    // What fits of a list, with the entry that says that there is more where something doesn't or where the list has one already.
    private static List<T> Fit<T>(IReadOnlyList<(T Item, bool IsMore)> items, Func<T> more, int used, int maxSize, Func<T, int> size, int separator = 1)
    {
        var all = items.Where(static z => !z.IsMore).Select(static z => z.Item).ToList();
        var said = items.Where(static z => z.IsMore).Select(static z => z.Item).ToList();
        if (said.Count == 0 && used + all.Sum(size) + ( separator * ( all.Count - 1 ) ) <= maxSize) return all;

        // The application's own words for it may be too long.
        var last = said.Count > 0 && used + size(said[0]) <= maxSize ? said[0] : more();
        used += size(last);
        var list = new List<T>();
        foreach (var item in all)
        {
            var next = used + separator + size(item);
            if (next > maxSize) continue;
            list.Add(item);
            used = next;
        }

        list.Add(last);
        return list;
    }

    private static string Shorten(string text, int maxSize)
    {
        if (Encoded(text) <= maxSize) return text;
        var used = Encoded(Ellipsis);
        var length = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            used += Encoded(rune.ToString());
            if (used > maxSize) break;
            length += rune.Utf16SequenceLength;
        }

        return text[..length] + Ellipsis;
    }

    private static byte[] ToJson<T>(T item, Action<Utf8JsonWriter, T> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            write(writer, item);
        }

        return buffer.WrittenSpan.ToArray();
    }

    private static int Encoded(string text)
    {
        var size = 0;
        foreach (var each in Encoding.UTF8.GetBytes(text))
        {
            size += each is >= 0x20 and <= 0x7E and not (byte)'%' ? 1 : 3;
        }

        return size;
    }
}
