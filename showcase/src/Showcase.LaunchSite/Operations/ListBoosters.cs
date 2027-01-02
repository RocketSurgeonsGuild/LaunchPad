using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

public static partial class ListBoosters
{
    /// <summary>The boosters at the launch site</summary>
    /// <param name="Status">Only those with this status. Leave it out for the inventory: the boosters free for a launch.</param>
    /// <param name="Page">The page, from 1.</param>
    /// <param name="PageSize">How many a page has, 100 at most.</param>
    [Validate]
    [RequireScope(Scopes.Read)]
    public sealed record Request(
        [property: IsInEnum] StockStatus? Status = null,
        [property: InclusiveBetween(1, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, Paging.MaxPageSize)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    public readonly union Result(OffsetPage<BoosterModel>, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        var status = request.Status ?? StockStatus.Available;
        var query = context.Boosters.AsNoTracking().Where(booster => booster.Status == status);
        var page = request.Within(Paging.DefaultPageSize, Paging.MaxPageSize);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(booster => booster.ArrivedAt)
                               .Skip(page.Skip)
                               .Take(page.PageSize)
                               .Select(booster => new BoosterModel(booster.Id, booster.SerialNumber, booster.Engines, booster.Status, booster.Flights, booster.ArrivedAt))
                               .ToListAsync(cancellationToken);
        return new OffsetPage<BoosterModel>(items, page.Page, page.PageSize, total);
    }
}
