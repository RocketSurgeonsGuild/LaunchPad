using Keryx;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;
using Sample.Core.Domain;
using Sample.Core.Models;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Core.Operations.Rockets;

/// <summary>
///     The rockets one page at a time, in serial number order, beside <see cref="ListRockets" />, which streams them all. Over HTTP the page's
///     Link header points at the first, previous, next and last pages.
/// </summary>
[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
public static partial class ListRocketPages
{
    /// <summary>
    ///     The request for one page of rockets
    /// </summary>
    /// <param name="RocketType">The type of the rocket</param>
    /// <param name="Page">The number of the page, from 1; the first page when it is null</param>
    /// <param name="PageSize">How many rockets a page holds, from 1 to 100; 10 when it is null</param>
    [Validate]
    public sealed record Request(
        RocketType? RocketType,
        [property: InclusiveBetween(1, int.MaxValue)] int? Page,
        [property: InclusiveBetween(1, 100)] int? PageSize
    ) : IRequest<Result>, IOffsetPageRequest;

    /// <summary>What the operation answers: the page, or the request's validation failures.</summary>
    public readonly union Result(OffsetPage<RocketModel>, UnprocessableEntity);

    public sealed partial class ListRocketPagesHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var page = request.Page ?? 1;
            var size = request.PageSize ?? 10;
            var query = dbContext.Rockets.AsQueryable();
            if (request.RocketType.HasValue) query = query.Where(z => z.Type == request.RocketType);
            var total = await query.LongCountAsync(cancellationToken).ConfigureAwait(false);
            var items = await ModelMapper.ProjectTo(query.OrderBy(z => z.SerialNumber).Skip(( page - 1 ) * size).Take(size))
                                         .ToListAsync(cancellationToken)
                                         .ConfigureAwait(false);
            return new OffsetPage<RocketModel>(items, page, size, total);
        }
    }
}
