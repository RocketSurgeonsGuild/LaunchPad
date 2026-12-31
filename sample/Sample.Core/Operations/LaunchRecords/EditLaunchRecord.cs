
using System.Text.Json.Serialization;
using Keryx;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;
using Sample.Core.Domain;
using Sample.Core.Models;

namespace Sample.Core.Operations.LaunchRecords;

[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
[UseStaticMapper(typeof(ModelMapper))]
[UseStaticMapper(typeof(StandardMapper))]
public static partial class EditLaunchRecord
{
    /// <summary>
    ///     The request that edits the launch record <paramref name="model" /> describes, with its current values and the version it was read
    ///     at as its entity tag, so the edit answers PreconditionFailed when the record changed since. The model doesn't name its rocket: the
    ///     request's <see cref="Request.RocketId" /> is left for the caller to set.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapperIgnoreTarget(nameof(Request.RocketId))]
    [MapProperty(nameof(LaunchRecordModel.Version), nameof(Request.IfMatch))]
    public static partial Request MapRequest(LaunchRecordModel model);

    /// <summary>
    ///     The launch record update request
    /// </summary>
    [Validate]
    [RequireScope(Scopes.WriteLaunchRecords)]
    public readonly partial record struct Request : IRequest<Result>
    {
        /// <summary>
        ///     The launch record to update
        /// </summary>
        [Must(nameof(IsAssigned))]
        public LaunchRecordId Id { get; init; }

        /// <summary>
        ///     The updated launch partner
        /// </summary>
        [NotEmpty]
        public string Partner { get; init; }

        /// <summary>
        ///     The updated launch payload
        /// </summary>
        [NotEmpty]
        public string Payload { get; init; }

        /// <summary>
        ///     The updated payload weight
        /// </summary>
        [GreaterThanOrEqualTo(0d)]
        public double PayloadWeightKg { get; init; }

        /// <summary>
        ///     The updated actual launch date
        /// </summary>
        public OffsetDateTime? ActualLaunchDate { get; init; }

        /// <summary>
        ///     The scheduled launch date
        /// </summary>
        public OffsetDateTime ScheduledLaunchDate { get; init; }

        /// <summary>
        ///     The update rocket id
        /// </summary>
        [Must(nameof(IsAssigned))]
        public RocketId RocketId { get; init; }

        /// <summary>
        ///     The version of the launch record the caller read, from the <c>If-Match</c> header over HTTP: the edit answers PreconditionFailed
        ///     when the record changed since. Without one the edit overwrites whatever is there.
        /// </summary>
        [IfMatch]
        public Guid? IfMatch { get; init; }

        internal bool IsAssigned(LaunchRecordId id) => !id.IsDefault && id.Value != Guid.Empty;

        internal bool IsAssigned(RocketId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>
    ///     The <see cref="Request" /> a Blazor form binds to: a readonly request can't be edited a field at a time.
    /// </summary>
    [Mutable<Request>]
    public partial class RequestViewModel;

    /// <summary>
    ///     The patch request
    /// </summary>
    /// <param name="Id">The rocket id</param>
    // A struct has a parameterless constructor too, so JsonRequired keeps the id required, as a class's constructor did
    [RequireScope(Scopes.WriteLaunchRecords)]
    public readonly partial record struct PatchRequest([property: JsonRequired] LaunchRecordId Id) : IRequest<Result>, IPropertyTracking<Request>
    {
        /// <summary>
        ///     The version of the launch record the caller read, from the <c>If-Match</c> header over HTTP, which the patched request is sent
        ///     with.
        /// </summary>
        [IfMatch]
        public Guid? IfMatch { get; init; }
    }

    /// <summary>
    ///     What the operation answers: the updated launch record, not found, or precondition failed when the record changed since the caller
    ///     read it.
    /// </summary>
    public readonly union Result(LaunchRecordModel, NotFound, PreconditionFailed, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class EditLaunchRecordHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            if (await FindLaunchRecord(dbContext, request.Id, cancellationToken) is not { } record) return new NotFound($"Launch record {request.Id} was not found");
            if (request.IfMatch is { } version && version != record.Version) return Changed(request.Id);

            Map(request, record);
            dbContext.Update(record);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException)
            {
                // saved by someone else between the read and the save
                return Changed(request.Id);
            }

            return ModelMapper.Map(record);
        }
    }

    // The patch is handled here rather than by the generated patch handler, whose GetRequest has to return a request and so cannot answer
    // NotFound: a missing launch record answers NotFound, and otherwise the patch is applied to its current values and sent through the mediator.
    // A class of its own: Keryx has one handler per class.
    public sealed partial class PatchLaunchRecordHandler(RocketDbContext dbContext, IMediator mediator)
    {
        private async ValueTask<Result> Handle(PatchRequest request, CancellationToken cancellationToken)
        {
            return await FindLaunchRecord(dbContext, request.Id, cancellationToken) is not { } launchRecord
                ? new NotFound($"Launch record {request.Id} was not found")
                : await mediator.Send(request.ApplyChanges(Map(launchRecord)) with { IfMatch = request.IfMatch }, cancellationToken).ConfigureAwait(false);
        }
    }

    private static PreconditionFailed Changed(LaunchRecordId id) => new($"Launch record {id} was changed since it was read");

    private static async Task<LaunchRecord?> FindLaunchRecord(RocketDbContext dbContext, LaunchRecordId id, CancellationToken cancellationToken) =>
        await dbContext.LaunchRecords.Include(z => z.Rocket).FirstOrDefaultAsync(z => z.Id == id, cancellationToken).ConfigureAwait(false);

    // internal, not private: dotnet format runs without the generators, can't see the generated ApplyChanges it feeds, and removes a private
    // one as unused (IDE0051)
    [MapperIgnoreSource(nameof(LaunchRecord.Rocket))]
    [MapProperty(nameof(LaunchRecord.Version), nameof(Request.IfMatch))]
    internal static partial Request Map(LaunchRecord model);

    [MapperIgnoreTarget(nameof(LaunchRecord.Rocket))]
    [MapperIgnoreTarget(nameof(LaunchRecord.Version))]
    [MapperIgnoreSource(nameof(Request.IfMatch))]
    private static partial void Map(Request request, LaunchRecord record);
}
