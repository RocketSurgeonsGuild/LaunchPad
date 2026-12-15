
using System.Text.Json.Serialization;
using Keryx;
using Riok.Mapperly.Abstractions;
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
    public readonly record struct Request([property: JsonRequired, Must(nameof(Request.IsAssigned))] LaunchRecordId Id) : IRequest<Result>
    {
        internal bool IsAssigned(LaunchRecordId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>What the operation answers: nothing, also when the record is already gone, since a delete is idempotent, or forbidden.</summary>
    public readonly union Result(NoContent, Forbidden, UnprocessableEntity);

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

            dbContext.Remove(rocket);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return NoContent.Value;
        }
    }
}
