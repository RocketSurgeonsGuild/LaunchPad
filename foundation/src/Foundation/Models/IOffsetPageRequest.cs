namespace Rocket.Surgery.LaunchPad.Foundation;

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
