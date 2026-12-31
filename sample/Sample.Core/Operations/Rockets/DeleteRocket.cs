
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

namespace Sample.Core.Operations.Rockets;

[PublicAPI]
[Mapper]
[UseStaticMapper(typeof(NodaTimeMapper))]
public static partial class DeleteRocket
{
    /// <summary>
    ///     The request to remove a rocket from the system
    /// </summary>
    /// <param name="Id">The id of the rocket to remove</param>
    [Validate]
    [RequireScope(Scopes.WriteRockets)]
    public readonly record struct Request([property: JsonRequired, Must(nameof(Request.IsAssigned))] RocketId Id) : IRequest<Result>
    {
        /// <summary>
        ///     The version of the rocket the caller read, from the <c>If-Match</c> header over HTTP: the delete answers PreconditionFailed when
        ///     the rocket changed since. Without one the rocket is deleted whatever it holds.
        /// </summary>
        [IfMatch]
        public Guid? IfMatch { get; init; }

        internal bool IsAssigned(RocketId id) => !id.IsDefault && id.Value != Guid.Empty;
    }

    /// <summary>
    ///     What the operation answers: nothing, also when the rocket is already gone, since a delete is idempotent, or precondition failed when
    ///     the rocket changed since the caller read it.
    /// </summary>
    public readonly union Result(NoContent, PreconditionFailed, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class DeleteRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            if (await dbContext.Rockets.FindAsync([request.Id], cancellationToken) is not { } rocket) return NoContent.Value;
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

        private static PreconditionFailed Changed(RocketId id) => new($"Rocket {id} was changed since it was read");
    }
}
