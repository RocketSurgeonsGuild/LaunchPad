
using System.Text.Json.Serialization;
using Keryx;
using Microsoft.EntityFrameworkCore;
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
public static partial class DeleteLaunchRecord
{
    /// <summary>
    ///     The request to delete a launch record
    /// </summary>
    /// <param name="Id">The id of the record to delete</param>
    [Validate]
    [RequireScope(Scopes.WriteLaunchRecords)]
    public readonly record struct Request([property: JsonRequired, Must(nameof(Request.IsAssigned))] LaunchRecordId Id) : IRequest<Result>
    {
        /// <summary>
        ///     The version of the launch record the caller read, from the <c>If-Match</c> header over HTTP: the delete answers
        ///     PreconditionFailed when the record changed since. Without one the record is deleted whatever it holds.
        /// </summary>
        [IfMatch]
        public Guid? IfMatch { get; init; }

        internal bool IsAssigned(LaunchRecordId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>
    ///     What the operation answers: nothing, also when the record is already gone, since a delete is idempotent, forbidden, or precondition
    ///     failed when the record changed since the caller read it.
    /// </summary>
    public readonly union Result(NoContent, Forbidden, PreconditionFailed, UnprocessableEntity, Unauthorized);

    [UsedImplicitly]
    public sealed partial class DeleteLaunchRecordHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            if (await dbContext.LaunchRecords.FindAsync([request.Id], cancellationToken) is not { } rocket)
            {
                return NoContent.Value;
            }

            // contrived for testing
            if (rocket.Id == LaunchRecordId.Create(new("bad361de-a6d5-425a-9cf6-f9b2dd236be6")))
                return new Forbidden("Unable to operate on given record");

            if (request.IfMatch is { } version && version != rocket.Version) return Changed(request.Id);

            dbContext.Remove(rocket);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (DbUpdateConcurrencyException)
            {
                // changed or deleted by someone else between the read and the save
                return Changed(request.Id);
            }

            return NoContent.Value;
        }

        private static PreconditionFailed Changed(LaunchRecordId id) => new($"Launch record {id} was changed since it was read");
    }
}
