using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

public static partial class ListLaunches
{
    /// <summary>The launches, the next to leave first</summary>
    /// <param name="Status">Only those with this status.</param>
    /// <param name="Page">The page, from 1.</param>
    /// <param name="PageSize">How many a page has, 100 at most.</param>
    [Validate]
    [RequireScope(Scopes.Read)]
    public sealed record Request(
        [property: IsInEnum] LaunchStatus? Status = null,
        [property: InclusiveBetween(1, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, Paging.MaxPageSize)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    public readonly union Result(OffsetPage<LaunchModel>, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        var query = context.Launches.AsNoTracking();
        if (request.Status is { } status) query = query.Where(launch => launch.Status == status);
        var page = request.Within(Paging.DefaultPageSize, Paging.MaxPageSize);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(launch => launch.PlannedFor).Skip(page.Skip).Take(page.PageSize).ToListAsync(cancellationToken);
        return new OffsetPage<LaunchModel>([.. items.Select(LaunchModel.From)], page.Page, page.PageSize, total);
    }
}
