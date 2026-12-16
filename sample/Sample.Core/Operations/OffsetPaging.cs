using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Sample.Core.Operations;

/// <summary>
///     How the samples' list operations page: the first page of <see cref="DefaultPageSize" /> items when the request doesn't say, and at most
///     <see cref="MaxPageSize" /> items a page. The requests' rules and the handlers read the numbers from here.
/// </summary>
[PublicAPI]
public static class OffsetPaging
{
    /// <summary>The number of the first page, the page a request that names none gets.</summary>
    public const int FirstPage = 1;

    /// <summary>How many items a page holds when the request doesn't say.</summary>
    public const int DefaultPageSize = 10;

    /// <summary>How many items a page holds at most.</summary>
    public const int MaxPageSize = 100;

    /// <summary>
    ///     The page <paramref name="request" /> asks for, of the items <paramref name="query" /> lists in order, each projected to a model with
    ///     <paramref name="project" />, with the count of them all.
    /// </summary>
    /// <param name="query">The items, in an order that keeps the pages from overlapping.</param>
    /// <param name="request">The page number and size the caller asked for; the defaults where it names none.</param>
    /// <param name="project">The projection of the page's items to the models the page holds.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="TEntity">The type of the items listed.</typeparam>
    /// <typeparam name="TModel">The type of the page's models.</typeparam>
    /// <returns>The page.</returns>
    public static async Task<OffsetPage<TModel>> ToOffsetPageAsync<TEntity, TModel>(
        this IOrderedQueryable<TEntity> query,
        IOffsetPageRequest request,
        Func<IQueryable<TEntity>, IQueryable<TModel>> project,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(project);
        var page = request.Page ?? FirstPage;
        var size = request.PageSize ?? DefaultPageSize;
        var total = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var items = await project(query.Skip(( page - FirstPage ) * size).Take(size)).ToListAsync(cancellationToken).ConfigureAwait(false);
        return new(items, page, size, total);
    }
}
