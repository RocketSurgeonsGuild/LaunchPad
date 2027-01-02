namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Turns what a request for a page asks for into a page a list operation can read: the first page and the default size where it doesn't say,
///     and the nearest value within the limits where it asks for one outside them. Foundation sets no limit of its own, and refuses nothing: a
///     validation rule on the request's members does, and has run by then.
/// </summary>
[PublicAPI]
public static class PageRequests
{
    /// <summary>The page and page size to read for <paramref name="request" />.</summary>
    /// <param name="request">The request for a page.</param>
    /// <param name="defaultPageSize">How many items a page holds when the request doesn't say.</param>
    /// <param name="maxPageSize">How many items a page holds at most.</param>
    /// <returns>The page, which is never before the first, and its size, from 1 to <paramref name="maxPageSize" />.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defaultPageSize" /> is less than 1, or more than <paramref name="maxPageSize" />.
    /// </exception>
    public static OffsetPageWindow Within(this IOffsetPageRequest request, int defaultPageSize, int maxPageSize)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfLessThan(defaultPageSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPageSize, defaultPageSize);
        return new(Math.Max(request.Page ?? 1, 1), Math.Clamp(request.PageSize ?? defaultPageSize, 1, maxPageSize));
    }

    /// <summary>How many items to read for <paramref name="request" />.</summary>
    /// <param name="request">The request for a page.</param>
    /// <param name="defaultLimit">How many items a page holds when the request doesn't say.</param>
    /// <param name="maxLimit">How many items a page holds at most.</param>
    /// <returns>The number of items, from 1 to <paramref name="maxLimit" />.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defaultLimit" /> is less than 1, or more than <paramref name="maxLimit" />.
    /// </exception>
    public static int LimitWithin(this ICursorPageRequest request, int defaultLimit, int maxLimit)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfLessThan(defaultLimit, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLimit, defaultLimit);
        return Math.Clamp(request.Limit ?? defaultLimit, 1, maxLimit);
    }
}
