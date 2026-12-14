using Keryx;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
using Sample.Core.Domain;
using Sample.Core.Models;
using NodaTimeMapper = Sample.Core.Models.NodaTimeMapper;

namespace Sample.Core.Operations.Rockets;

[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
public static partial class ListRockets
{
    // ListRocketPages answers the same rockets one page at a time.
    /// <summary>
    ///     The request to search for different rockets
    /// </summary>
    /// <param name="RocketType">The type of the rocket</param>
    public sealed record Request(RocketType? RocketType) : IStreamRequest<RocketModel>;

    public sealed partial class ListRocketsHandler(RocketDbContext dbContext)
    {
        private IAsyncEnumerable<RocketModel> Handle(Request request, CancellationToken cancellationToken)
        {
            var query = dbContext.Rockets.AsQueryable();
            if (request.RocketType.HasValue) query = query.Where(z => z.Type == request.RocketType);
            return ModelMapper.ProjectTo(query).AsAsyncEnumerable();
        }
    }
}
