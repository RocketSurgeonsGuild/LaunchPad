
using Keryx;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;
using Sample.Core.Domain;
using Sample.Core.Models;

namespace Sample.Core.Operations.Rockets;

[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
public static partial class GetRocketLaunchRecord
{
    [Validate]
    [RequireScope(Scopes.ReadLaunchRecords)]
    public readonly record struct Request : IRequest<Result>
    {
        /// <summary>
        ///     The rocket id
        /// </summary>
        [Must(nameof(IsAssigned))]
        public RocketId Id { get; init; }

        /// <summary>
        ///     The launch record id
        /// </summary>
        [Must(nameof(IsAssigned))]
        public LaunchRecordId LaunchRecordId { get; init; }

        internal bool IsAssigned(RocketId id) => !id.IsDefault && id.Value != Guid.Empty;

        internal bool IsAssigned(LaunchRecordId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>What the operation answers: the launch record, or not found when the rocket has no launch record with that ID.</summary>
    public readonly union Result(LaunchRecordModel, NotFound, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class GetRocketLaunchRecordHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken) =>
            await dbContext
                 .LaunchRecords
                 .Include(x => x.Rocket)
                 .FirstOrDefaultAsync(x => x.Id == request.LaunchRecordId && x.RocketId == request.Id, cancellationToken) is { } record
                ? ModelMapper.Map(record)
                : new NotFound($"Launch record {request.LaunchRecordId} of rocket {request.Id} was not found");
    }
}
