using Keryx;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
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
    public sealed record Request(
        RocketType? RocketType,
        [property: InclusiveBetween(1, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, 100)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    /// <summary>What the operation answers: the page, or the request's validation failures.</summary>
    public readonly union Result(OffsetPage<LaunchRecordModel>, UnprocessableEntity);

    public sealed partial class ListLaunchRecordsHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var page = request.Page ?? 1;
            var size = request.PageSize ?? 10;
            var query = dbContext
                       .LaunchRecords
                       .Include(x => x.Rocket)
                       .AsQueryable();
            if (request.RocketType.HasValue) query = query.Where(z => z.Rocket.Type == request.RocketType);
            var total = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);
            var items = await Project(query.OrderBy(z => z.Id).Skip(( page - 1 ) * size).Take(size))
                             .ToListAsync(cancellationToken)
                             .ConfigureAwait(false);
            return new OffsetPage<LaunchRecordModel>(items, page, size, total);
        }
    }

    private static partial IQueryable<LaunchRecordModel> Project(IQueryable<LaunchRecord> queryable);
}
