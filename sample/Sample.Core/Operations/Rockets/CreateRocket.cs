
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
public static partial class CreateRocket
{
    /// <summary>
    ///     The operation to create a new rocket record
    /// </summary>
    [Validate]
    [RequireScope(Scopes.WriteRockets)]
    public readonly record struct Request : IRequest<Result>
    {
        /// <summary>
        ///     The serial number of the rocket
        /// </summary>
        [NotEmpty]
        [MinLength(10)]
        [MaxLength(30)]
        public string SerialNumber { get; init; }

        /// <summary>
        ///     The type of rocket
        /// </summary>
        [IsInEnum]
        public RocketType Type { get; init; }

        /// <summary>
        ///     A key the caller chooses for this rocket, from the <c>Idempotency-Key</c> header over HTTP: the request sent again with it is
        ///     answered with the first answer and creates nothing, so a caller that lost the answer can retry safely.
        /// </summary>
        [IdempotencyKey]
        public string? IdempotencyKey { get; init; }
    }

    /// <summary>
    ///     The <see cref="Request" /> a Blazor form binds to: a readonly request can't be edited a field at a time.
    /// </summary>
    [Mutable<Request>]
    public partial class RequestViewModel;

    /// <summary>
    ///     The identifier of the rocket that was created
    /// </summary>
    [Creates(typeof(GetRocket.Request))]
    public record Response
    {
        /// <summary>
        ///     The rocket id
        /// </summary>
        public RocketId Id { get; init; }
    }

    /// <summary>The rocket that already has the serial number, in the conflict's problem details.</summary>
    /// <param name="Id">The rocket's id.</param>
    /// <param name="Type">The rocket's type.</param>
    /// <param name="Sn">The serial number.</param>
    [IncludeInJsonContext]
    public sealed record ExistingRocket(RocketId Id, RocketType Type, string Sn);

    /// <summary>
    ///     What the operation answers: the new rocket's id, or a conflict with an existing rocket, or with a request that is still running with
    ///     the same idempotency key.
    /// </summary>
    public readonly union Result(Response, Conflict, UnprocessableEntity, Unauthorized, Forbidden);

    public sealed partial class CreateRocketHandler(RocketDbContext dbContext)
    {
        private async ValueTask<Result> Handle(Request request, CancellationToken cancellationToken)
        {
            var existingRocket = await dbContext
                                      .Rockets.AsQueryable()
                                      .FirstOrDefaultAsync(z => z.SerialNumber == request.SerialNumber, cancellationToken);
            if (existingRocket is { })
            {
                return new Conflict("A Rocket already exists with that serial number!")
                {
                    Title = "Rocket Creation Failed",
                    Properties = new Dictionary<string, object?>
                    {
                        ["data"] = new ExistingRocket(existingRocket.Id, existingRocket.Type, existingRocket.SerialNumber),
                    },
                };
            }

            var rocket = Map(request);
            await dbContext.AddAsync(rocket, cancellationToken).ConfigureAwait(false);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return new Response
            {
                Id = rocket.Id,
            };
        }
    }

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    [MapperIgnoreSource(nameof(Request.IdempotencyKey))]
    private static partial ReadyRocket Map(Request request);
}
