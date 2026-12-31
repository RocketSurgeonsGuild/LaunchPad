
using Keryx;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;
using Sample.Core.Domain;
using Sample.Core.Models;

namespace Sample.Core.Operations.Rockets;

[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
[UseStaticMapper(typeof(ModelMapper))]
[UseStaticMapper(typeof(StandardMapper))]
public static partial class EditRocket
{
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapProperty(nameof(ReadyRocket.Version), nameof(Request.IfMatch))]
    public static partial Request MapRequest(ReadyRocket model);

    /// <summary>
    ///     The request that edits the rocket <paramref name="model" /> describes, with its current values and the version it was read at as
    ///     its entity tag, so the edit answers PreconditionFailed when the rocket changed since.
    /// </summary>
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapProperty(nameof(RocketModel.Sn), nameof(Request.SerialNumber))]
    [MapProperty(nameof(RocketModel.Version), nameof(Request.IfMatch))]
    public static partial Request MapRequest(RocketModel model);

    /// <summary>
    ///     The edit operation to update a rocket
    /// </summary>
    [Validate]
    [RequireScope(Scopes.WriteRockets)]
    public readonly record struct Request : IRequest<Result>
    {
        /// <summary>
        ///     The rocket id
        /// </summary>
        [Must(nameof(IsAssigned))]
        public RocketId Id { get; init; }

        /// <summary>
        ///     The serial number of the rocket
        /// </summary>
        [NotEmpty]
        [MinLength(10)]
        [MaxLength(30)]
        public string SerialNumber { get; init; }

        /// <summary>
        ///     The type of the rocket
        /// </summary>
        [IsInEnum]
        public RocketType Type { get; init; }

        /// <summary>
        ///     The version of the rocket the caller read, from the <c>If-Match</c> header over HTTP: the edit answers PreconditionFailed when
        ///     the rocket changed since. Without one the edit overwrites whatever is there.
        /// </summary>
        [IfMatch]
        public Guid? IfMatch { get; init; }

        internal bool IsAssigned(RocketId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>
    ///     The <see cref="Request" /> a Blazor form binds to: a readonly request can't be edited a field at a time.
    /// </summary>
    [Mutable<Request>]
    public partial class RequestViewModel;

    /// <summary>
    ///     The changes to apply to a rocket. They are applied to the rocket's current values, and the resulting <see cref="Request" /> is validated and
    ///     sent through the mediator.
    /// </summary>
    [RequireScope(Scopes.WriteRockets)]
    public readonly partial record struct PatchRequest : IRequest<Result>, IPropertyTracking<Request>
    {
        /// <summary>
        ///     The rocket id
        /// </summary>
        public RocketId Id { get; init; }

        /// <summary>
        ///     The version of the rocket the caller read, from the <c>If-Match</c> header over HTTP, which the patched request is sent with.
        /// </summary>
        [IfMatch]
        public Guid? IfMatch { get; init; }
    }

    /// <summary>What the operation answers: the updated rocket, not found, or precondition failed when the rocket changed since the caller read it.</summary>
    public readonly union Result(RocketModel, NotFound, PreconditionFailed, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class EditRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            if (await FindRocket(dbContext, request.Id, cancellationToken) is not { } rocket) return new NotFound($"Rocket {request.Id} was not found");
            if (request.IfMatch is { } version && version != rocket.Version) return Changed(request.Id);
            Map(request, rocket);
            dbContext.Update(rocket);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException)
            {
                // saved by someone else between the read and the save
                return Changed(request.Id);
            }

            return ModelMapper.Map(rocket);
        }
    }

    // The patch is handled here rather than by the generated patch handler, whose GetRequest has to return a request and so cannot answer
    // NotFound: a missing rocket answers NotFound, and otherwise the patch is applied to the rocket's current values and sent through the mediator.
    // A class of its own: Keryx has one handler per class.
    public sealed partial class PatchRocketHandler(RocketDbContext dbContext, IMediator mediator)
    {
        private async ValueTask<Result> Handle(PatchRequest request, CancellationToken cancellationToken)
        {
            return await FindRocket(dbContext, request.Id, cancellationToken) is not { } rocket
                ? new NotFound($"Rocket {request.Id} was not found")
                : await mediator.Send(request.ApplyChanges(MapRequest(rocket)) with { IfMatch = request.IfMatch }, cancellationToken).ConfigureAwait(false);
        }
    }

    private static PreconditionFailed Changed(RocketId id) => new($"Rocket {id} was changed since it was read");

    private static async Task<ReadyRocket?> FindRocket(RocketDbContext dbContext, RocketId id, CancellationToken cancellationToken) =>
        await dbContext.Rockets.FindAsync([id], cancellationToken).ConfigureAwait(false);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    [MapperIgnoreSource(nameof(Request.IfMatch))]
    private static partial void Map(Request request, ReadyRocket record);
}
