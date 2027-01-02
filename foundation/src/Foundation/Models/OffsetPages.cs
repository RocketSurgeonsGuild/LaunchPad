namespace Rocket.Surgery.LaunchPad.Foundation;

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
