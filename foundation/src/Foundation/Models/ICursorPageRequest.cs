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
