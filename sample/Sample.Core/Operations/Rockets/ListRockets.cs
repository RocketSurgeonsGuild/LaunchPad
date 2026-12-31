using Keryx;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;
using Sample.Core.Domain;
using Sample.Core.Models;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Core.Operations.Rockets;

/// <summary>
///     The rockets one page at a time, in serial number order. Over HTTP the page's Link header points at the first, previous, next and last
///     pages.
/// </summary>
[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
public static partial class ListRockets
{
    /// <summary>
    ///     The request for one page of rockets
    /// </summary>
    /// <param name="RocketType">The type of the rocket</param>
    /// <param name="Page">The number of the page, from 1; the first page when it is null</param>
    /// <param name="PageSize">How many rockets a page holds, from 1 to 100; 10 when it is null</param>
    [Validate]
    [RequireScope(Scopes.ReadRockets)]
    public sealed record Request(
        RocketType? RocketType,
        [property: InclusiveBetween(OffsetPaging.FirstPage, int.MaxValue)] int? Page = null,
        [property: InclusiveBetween(1, OffsetPaging.MaxPageSize)] int? PageSize = null
    ) : IRequest<Result>, IOffsetPageRequest;

    /// <summary>What the operation answers: the page, or the request's validation failures.</summary>
    public readonly union Result(OffsetPage<RocketModel>, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class ListRocketsHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var query = dbContext.Rockets.AsQueryable();
            if (request.RocketType.HasValue) query = query.Where(z => z.Type == request.RocketType);
            return await query.OrderBy(z => z.SerialNumber).ToOffsetPageAsync(request, ModelMapper.ProjectTo, cancellationToken).ConfigureAwait(false);
        }
    }
}
