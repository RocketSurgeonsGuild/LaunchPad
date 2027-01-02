namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     What a list operation reads for a page: the page and its size, within the limits of the application, and how many items come before it.
/// </summary>
/// <seealso cref="PageRequests" />
[PublicAPI]
public sealed record OffsetPageWindow
{
    internal OffsetPageWindow(int page, int pageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    /// <summary>The number of the page, from 1.</summary>
    public int Page { get; }

    /// <summary>How many items the page holds at most, from 1.</summary>
    public int PageSize { get; }

    /// <summary>
    ///     How many items come before the page. It is <see cref="int.MaxValue" /> where they are more than an <see cref="int" /> counts, so a page
    ///     number far behind the last page of a list that is no longer than that skips every item and doesn't start over.
    /// </summary>
    public int Skip => (int)Math.Min(int.MaxValue, ( Page - 1L ) * PageSize);
}
