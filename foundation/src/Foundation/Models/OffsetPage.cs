using System.Runtime.Serialization;

namespace Rocket.Surgery.LaunchPad.Foundation;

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
