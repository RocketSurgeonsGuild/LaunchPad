using System.Runtime.Serialization;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The members of a request that asks for one page of a cursor paged list: where the page starts and how many items it holds. The request
///     declares them itself (as query string members of a GET), and its response is a <see cref="CursorPage{T}" />.
/// </summary>
[PublicAPI]
public interface ICursorPageRequest
{
    /// <summary>The cursor of the page to answer, the <see cref="CursorPage{T}.Next" /> of the page before it; null for the first page.</summary>
    string? After { get; }

    /// <summary>How many items the page holds at most; null for the handler's default.</summary>
    int? Limit { get; }
}

/// <summary>
///     The members of a request that asks for one page of an offset paged list: the page number, from 1, and how many items a page holds. The
///     request declares them itself (as query string members of a GET), and its response is an <see cref="OffsetPage{T}" />.
/// </summary>
[PublicAPI]
public interface IOffsetPageRequest
{
    /// <summary>The number of the page to answer, from 1; null for the first page.</summary>
    int? Page { get; }

    /// <summary>How many items a page holds; null for the handler's default.</summary>
    int? PageSize { get; }
}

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
    public IReadOnlyList<T> Items { get; init => field = PageItems.Writable(value); } = new List<T>();

    /// <summary>The cursor of the next page, which a request sends as its <see cref="ICursorPageRequest.After" />; null on the last page.</summary>
    [DataMember(Order = 2)]
    public string? Next { get; init; }
}

/// <summary>
///     One page of a list that is read by page number: the items, the page's number and size, and how many items the whole list has. The HTTP
///     servers send a <c>Link</c> header with <c>first</c> and <c>last</c>, and <c>prev</c> and <c>next</c> where there is one.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
[PublicAPI]
[DataContract]
public sealed record OffsetPage<T>
{
    /// <summary>An empty first page.</summary>
    public OffsetPage() { }

    /// <summary>A page of items.</summary>
    /// <param name="items">The items of the page.</param>
    /// <param name="page">The number of the page, from 1.</param>
    /// <param name="pageSize">How many items a page holds.</param>
    /// <param name="totalCount">How many items the whole list has.</param>
    public OffsetPage(IReadOnlyList<T> items, int page, int pageSize, long totalCount)
    {
        Items = items;
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    /// <summary>The items of the page.</summary>
    [DataMember(Order = 1)]
    public IReadOnlyList<T> Items { get; init => field = PageItems.Writable(value); } = new List<T>();

    /// <summary>The number of the page, from 1.</summary>
    [DataMember(Order = 2)]
    public int Page { get; init; } = 1;

    /// <summary>How many items a page holds.</summary>
    [DataMember(Order = 3)]
    public int PageSize { get; init; }

    /// <summary>How many items the whole list has.</summary>
    [DataMember(Order = 4)]
    public long TotalCount { get; init; }
}

/// <summary>
///     How many pages an offset paged list has. A member of the page itself would travel with it, in JSON and as a GraphQL field, so the count is
///     an extension of <see cref="OffsetPage{T}" />, and <see cref="Count" /> takes the numbers of a page a client generated from an API
///     document.
/// </summary>
[PublicAPI]
public static class OffsetPages
{
    /// <summary>How many pages a list of <paramref name="totalCount" /> items has, <paramref name="pageSize" /> to a page; one when it is empty.</summary>
    /// <param name="totalCount">How many items the whole list has.</param>
    /// <param name="pageSize">How many items a page holds; one page when it isn't positive.</param>
    /// <returns>The number of pages, from 1.</returns>
    public static int Count(long totalCount, int pageSize) =>
        pageSize <= 0 || totalCount <= 0 ? 1 : (int)Math.Min(int.MaxValue, ( ( totalCount - 1 ) / pageSize ) + 1);

    extension<T>(OffsetPage<T> page)
    {
        /// <summary>How many pages the list of the page has; one when it is empty.</summary>
        public int PageCount => Count(page.TotalCount, page.PageSize);
    }
}

internal static class PageItems
{
    // protobuf-net writes a repeated member only through a collection it could add to: an array or another read-only list is copied.
    public static IReadOnlyList<T> Writable<T>(IReadOnlyList<T> items) => items is ICollection<T> { IsReadOnly: false } ? items : new List<T>(items);
}
