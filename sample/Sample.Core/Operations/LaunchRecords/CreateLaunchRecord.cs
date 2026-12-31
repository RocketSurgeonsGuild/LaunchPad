using System.ComponentModel.DataAnnotations;
using Keryx;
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
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Source)]
[UseStaticMapper(typeof(NodaTimeMapper))]
[UseStaticMapper(typeof(ModelMapper))]
[UseStaticMapper(typeof(StandardMapper))]
public static partial class CreateLaunchRecord
{
    /// <summary>
    ///     Create a launch record
    /// </summary>
    [Validate]
    [RequireScope(Scopes.WriteLaunchRecords)]
    public readonly record struct Request : IRequest<Result>
    {
        /// <summary>
        ///     The rocket to use
        /// </summary>
        // Required for the OpenAPI document; the rule checks that it is assigned.
        [Required]
        [Must(nameof(IsAssigned))]
        public RocketId RocketId { get; init; }

        /// <summary>
        ///     The launch partner
        /// </summary>
        [NotEmpty]
        public string? Partner { get; init; }

        /// <summary>
        ///     The launch partners payload
        /// </summary>
        [NotEmpty]
        public string? Payload { get; init; }

        /// <summary>
        ///     The payload weight
        /// </summary>
        [GreaterThanOrEqualTo(0d)]
        public double PayloadWeightKg { get; init; }

        /// <summary>
        ///     The actual launch date
        /// </summary>
        public OffsetDateTime? ActualLaunchDate { get; init; }

        /// <summary>
        ///     The intended launch date
        /// </summary>
        [Required]
        public OffsetDateTime ScheduledLaunchDate { get; init; }

        /// <summary>
        ///     A key the caller chooses for this launch record, from the <c>Idempotency-Key</c> header over HTTP: the request sent again with it
        ///     is answered with the first answer and creates nothing, so a caller that lost the answer can retry safely.
        /// </summary>
        [IdempotencyKey]
        public string? IdempotencyKey { get; init; }

        internal bool IsAssigned(RocketId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>
    ///     The <see cref="Request" /> a Blazor form binds to: a readonly request can't be edited a field at a time.
    /// </summary>
    [Mutable<Request>]
    public partial class RequestViewModel;

    /// <summary>
    ///     The launch record creation response
    /// </summary>
    [Creates(typeof(GetLaunchRecord.Request))]
    public record Response
    {
        /// <summary>
        ///     The id of the new launch record
        /// </summary>
        public LaunchRecordId Id { get; init; }
    }

    /// <summary>
    ///     What the operation answers: the new launch record's id, not found when its rocket doesn't exist, or a conflict with a request that is
    ///     still running with the same idempotency key.
    /// </summary>
    public readonly union Result(Response, NotFound, Conflict, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class CreateLaunchRecordHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var record = Map(request);

            if (await dbContext.Rockets.FindAsync([request.RocketId], cancellationToken) is not { } rocket)
            {
                return new NotFound($"Rocket {request.RocketId} was not found");
            }

            record.Rocket = rocket;

            await dbContext.AddAsync(record, cancellationToken).ConfigureAwait(false);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return new Response
            {
                Id = record.Id,
            };
        }
    }

    [MapperIgnoreSource(nameof(Request.IdempotencyKey))]
    private static partial LaunchRecord Map(Request request);
}
