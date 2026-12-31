using Keryx;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;
using Sample.Core.Domain;
using Sample.Core.Models;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Core.Operations.LaunchRecords;

/// <summary>
///     The launch records one page at a time, in the order of their IDs, so the pages don't overlap. Over HTTP the page's Link header points at
///     the first, previous, next and last pages.
/// </summary>
[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
[UseStaticMapper(typeof(ModelMapper))]
[UseStaticMapper(typeof(StandardMapper))]
public static partial class ListLaunchRecords
{
    /// <summary>
    ///     The request for one page of launch records
    /// </summary>
    /// <param name="RocketType">The type of the rocket that launched them</param>
    /// <param name="Page">The number of the page, from 1; the first page when it is null</param>
    /// <param name="PageSize">How many launch records a page holds, from 1 to 100; 10 when it is null</param>
    [Validate]
    [RequireScope(Scopes.ReadLaunchRecords)]
    public sealed record Request(
        RocketType? RocketType,
        [property: InclusiveBetween(OffsetPaging.FirstPage, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, OffsetPaging.MaxPageSize)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    /// <summary>What the operation answers: the page, or the request's validation failures.</summary>
    public readonly union Result(OffsetPage<LaunchRecordModel>, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class ListLaunchRecordsHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var query = dbContext
                       .LaunchRecords
                       .Include(x => x.Rocket)
                       .AsQueryable();
            if (request.RocketType.HasValue) query = query.Where(z => z.Rocket.Type == request.RocketType);
            return await query.OrderBy(z => z.Id).ToOffsetPageAsync(request, Project, cancellationToken).ConfigureAwait(false);
        }
    }

    private static partial IQueryable<LaunchRecordModel> Project(IQueryable<LaunchRecord> queryable);
}
