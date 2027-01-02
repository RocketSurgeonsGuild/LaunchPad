using System.Runtime.Serialization;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     One page of a list that is read with a cursor: the items, and the cursor of the next page. The HTTP servers send a <c>Link</c> header with
///     <c>rel="next"</c> when there is a next page.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
[PublicAPI]
[DataContract]
public sealed record CursorPage<T>
{
    /// <summary>An empty last page.</summary>
    public CursorPage() { }

    /// <summary>A page of items, and the cursor of the page after it.</summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="next">The cursor of the next page; null on the last page.</param>
    public CursorPage(IReadOnlyList<T> items, string? next)
    {
        Items = items;
        Next = next;
    }

    /// <summary>The items of the page.</summary>
    [DataMember(Order = 1)]
    // A list and not [], which is an array: protobuf-net adds what it reads to the collection that is there.
    public IReadOnlyList<T> Items { get; init => field = PageItems.Writable(value); } = new List<T>();

    /// <summary>The cursor of the next page, which a request sends as its <see cref="ICursorPageRequest.After" />; null on the last page.</summary>
    [DataMember(Order = 2)]
    public string? Next { get; init; }
}
