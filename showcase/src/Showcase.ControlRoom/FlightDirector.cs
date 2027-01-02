using Keryx;

using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;

using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Operations;

namespace Showcase.ControlRoom;

/// <summary>
///     The control room at work: on every tick it moves the flights on, and then tells whoever watches where the rockets are. It has no user, so
///     it says which service it is and what that one may do.
/// </summary>
internal sealed partial class FlightDirector(
    IServiceScopeFactory scopes,
    IEventPusher watchers,
    IOptions<ControlRoomOptions> options,
    TimeProvider time,
    ILogger<FlightDirector> logger
) : BackgroundService
{
    private static readonly ServiceIdentity Identity = new("control-room-flight-director", Scopes.Fly);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.Tick, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                AdvanceFlights.Response response;
                await using (var scope = scopes.CreateAsyncScope(Identity))
                {
                    var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new AdvanceFlights.Request(), stoppingToken);
                    if (result.Value is not AdvanceFlights.Response advanced) continue;
                    response = advanced;
                }

                // Pushed after the save, and to whoever is connected now: a push is not kept, and a watcher that comes later reads the flights.
                foreach (var change in response.Changes)
                {
                    LogChanged(logger, change.Mission, change.Status);
                    await watchers.PushAsync(change);
                }

                foreach (var position in response.Positions)
                {
                    await watchers.PushAsync(position);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The database may be away for a moment, or a watcher's connection broke: the next tick tries again.
                LogFailed(logger, exception);
            }
        }
    }

    [LoggerMessage(LogLevel.Information, "Flight {Mission} is {Status}")]
    private static partial void LogChanged(ILogger logger, string mission, FlightStatus status);

    [LoggerMessage(LogLevel.Warning, "The flight director could not move the flights on")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
