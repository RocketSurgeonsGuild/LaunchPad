using Keryx;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core;
using Sample.Core.Models;
using Sample.Core.Operations.Rockets;

namespace Sample.Worker;

public class BackgroundWorker(ILogger<BackgroundWorker> logger, IServiceScopeFactory scopeFactory) : BackgroundService
{
    // Nobody sends this request, so the application says who it is itself, and what it may do: no more than it needs.
    private static readonly ServiceIdentity Identity = new("sample-worker", Scopes.ReadRockets);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await using (var scope = scopeFactory.CreateAsyncScope(Identity))
            {
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                // the first page of rockets: a request without a page or page size is valid, so the result is the page
                var result = await mediator.Send(new ListRockets.Request(null), stoppingToken);
                if (result.Value is OffsetPage<RocketModel> page && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Rockets: {TotalCount}, the first page: {@Items}", page.TotalCount, page.Items);
                }
            }

            await Task.Delay(1000, stoppingToken).ConfigureAwait(false);
        }
    }
}
