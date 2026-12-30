using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Sample.Events;

namespace Sample.LaunchControl;

public static partial class CreateLaunch
{
    /// <summary>Launch a rocket</summary>
    /// <param name="Rocket">The name of the rocket</param>
    /// <param name="Pad">The pad it leaves: 39A, or 4E, whose rockets the ground station sees five seconds later. Nobody tracks any other pad.</param>
    [Validate]
    public sealed record Request([property: NotEmpty] string Rocket, [property: NotEmpty] string Pad) : IRequest<Result>;

    /// <summary>The launch</summary>
    /// <param name="Id">The id of the launch</param>
    public sealed record Response(Guid Id);

    public readonly union Result(Response, UnprocessableEntity);

    private static async ValueTask<Result> Handle(
        Request request,
        LaunchContext context,
        IEventPublisher events,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var launch = new Launch { Id = Guid.CreateVersion7(), Rocket = request.Rocket, Pad = request.Pad, LaunchedAt = time.GetUtcNow() };
        context.Launches.Add(launch);
        // Published before the save: the event is a row of the outbox, and is committed with the launch or not at all.
        await events.PublishAsync(new RocketLaunched(launch.Id, launch.Rocket, launch.Pad, launch.LaunchedAt), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return new Response(launch.Id);
    }
}

[Operation<CreateLaunch.Request>]
internal static partial class LaunchesEndpoints;
