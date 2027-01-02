using Keryx;

using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;

using Showcase.Factory.Operations;

namespace Showcase.Factory;

/// <summary>
///     The factory at work: it moves the assembly line on every tick, and takes a delivery of parts now and then. It has no user, so it says
///     which service it is and what that one may do.
/// </summary>
internal sealed partial class AssemblyLine(IServiceScopeFactory scopes, IOptions<FactoryOptions> options, TimeProvider time, ILogger<AssemblyLine> logger)
    : BackgroundService
{
    private static readonly ServiceIdentity Identity = new("factory-assembly-line", Scopes.Assemble, Scopes.Supply);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var nextDelivery = time.GetUtcNow() + settings.SupplyEvery;
        using var timer = new PeriodicTimer(settings.Tick, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope(Identity);
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                if (time.GetUtcNow() >= nextDelivery)
                {
                    nextDelivery = time.GetUtcNow() + settings.SupplyEvery;
                    await sender.Send(new RestockParts.Request(settings.EnginesPerDelivery), stoppingToken);
                }

                var result = await sender.Send(new AdvanceAssemblyLine.Request(), stoppingToken);
                if (result.Value is AdvanceAssemblyLine.Response { Completed: > 0 } or AdvanceAssemblyLine.Response { Started: > 0 })
                {
                    var response = (AdvanceAssemblyLine.Response)result.Value;
                    LogAdvanced(logger, response.Completed, response.Started);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The database may be away for a moment: the next tick tries again.
                LogFailed(logger, exception);
            }
        }
    }

    [LoggerMessage(LogLevel.Information, "The assembly line finished {Completed} and started {Started} orders")]
    private static partial void LogAdvanced(ILogger logger, int completed, int started);

    [LoggerMessage(LogLevel.Warning, "The assembly line could not move on")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
