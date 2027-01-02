using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

public static partial class ListPayloads
{
    /// <summary>The payloads at the launch site</summary>
    /// <param name="Status">Only those with this status. Leave it out for the inventory: the payloads free for a launch.</param>
    /// <param name="Page">The page, from 1.</param>
    /// <param name="PageSize">How many a page has, 100 at most.</param>
    [Validate]
    [RequireScope(Scopes.Read)]
    public sealed record Request(
        [property: IsInEnum] StockStatus? Status = null,
        [property: InclusiveBetween(1, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, Paging.MaxPageSize)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    public readonly union Result(OffsetPage<PayloadModel>, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        var status = request.Status ?? StockStatus.Available;
        var query = context.Payloads.AsNoTracking().Where(payload => payload.Status == status);
        var page = request.Within(Paging.DefaultPageSize, Paging.MaxPageSize);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(payload => payload.ArrivedAt)
                               .Skip(page.Skip)
                               .Take(page.PageSize)
                               .Select(payload => new PayloadModel(payload.Id, payload.Name, payload.Kind, payload.MassKilograms, payload.Status, payload.ArrivedAt))
                               .ToListAsync(cancellationToken);
        return new OffsetPage<PayloadModel>(items, page.Page, page.PageSize, total);
    }
}
