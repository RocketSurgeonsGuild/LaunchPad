using System.Globalization;
using System.Text.Json;

using ConsoleAppFramework;

using Refit;

using Showcase.MissionTool.LaunchSite;

namespace Showcase.MissionTool;

/// <summary>The commands. ConsoleAppFramework creates the class from the host's services.</summary>
internal sealed class MissionCommands(ILaunchSiteClient launchSite, TimeProvider time)
{
    /// <summary>Says what the launch site has and what it plans. It is the root command, so it runs when no command is given.</summary>
    [Command("")]
    public Task<int> Default(CancellationToken cancellationToken) => Status(cancellationToken);

    /// <summary>Says what the launch site has and what it plans.</summary>
    [Command("status")]
    public Task<int> Status(CancellationToken cancellationToken) =>
        Try(
            async () =>
            {
                var inventory = await launchSite.GetInventory(cancellationToken);
                Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Boosters: {inventory.Boosters}  Payloads: {inventory.Payloads}  Launches waiting: {inventory.LaunchesWaiting}"));
                var launches = await launchSite.ListLaunches(null, 1, 20, cancellationToken);
                foreach (var launch in launches.Items)
                {
                    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{launch.PlannedFor.UtcDateTime:yyyy-MM-dd HH:mm}Z  {launch.Status,-10} pad {launch.Pad,-4} {launch.Mission}"));
                }

                if (launches.Items.Count == 0) Console.WriteLine("No launches are planned.");
            }
        );

    /// <summary>Plans a launch.</summary>
    /// <param name="mission">What the launch is called.</param>
    /// <param name="pad">The pad it leaves from: 39A, 40 or 4E.</param>
    /// <param name="inMinutes">How many minutes from now it leaves.</param>
    [Command("plan")]
    public Task<int> Plan(string mission, string pad = "39A", int inMinutes = 5, CancellationToken cancellationToken = default) =>
        Try(
            async () =>
            {
                // The key makes a second send of this command's request plan nothing twice. Each run is a new request.
                var planned = await launchSite.PlanLaunch(
                    new() { Mission = mission, Pad = pad, PlannedFor = time.GetUtcNow().AddMinutes(inMinutes) },
                    Guid.NewGuid().ToString(),
                    cancellationToken
                );
                Console.WriteLine($"Planned {mission} as launch {planned.Id}.");
            }
        );

    // The launch site answers a refusal or a broken rule as problem details, which is what the person at the terminal wants to read.
    private static async Task<int> Try(Func<Task> command)
    {
        try
        {
            await command();
            return 0;
        }
        catch (ApiException exception) when (Unreachable(exception) is null)
        {
            var said = exception.ReasonPhrase ?? exception.StatusCode.ToString();
            if (exception.Content is { Length: > 0 } content)
            {
                try
                {
                    if (JsonSerializer.Deserialize(content, LaunchSiteJson.Default.ProblemDetails) is { } problem) said = problem.Detail ?? problem.Title ?? said;
                }
                catch (JsonException)
                {
                    // not problem details: the status says what there is to say
                }
            }

            Console.Error.WriteLine($"The launch site said no ({(int)exception.StatusCode}): {said}");
            return 1;
        }
        catch (Exception exception) when (Unreachable(exception) is not null)
        {
            Console.Error.WriteLine($"No answer: {Unreachable(exception)!.Message}");
            return 2;
        }
        catch (InvalidOperationException exception)
        {
            // the tool's own sign-in, which says what is wrong
            Console.Error.WriteLine(exception.Message);
            return 3;
        }
    }

    // Refit wraps a request that never got an answer, the tool's sign-in among them.
    private static HttpRequestException? Unreachable(Exception exception) => exception as HttpRequestException ?? exception.InnerException as HttpRequestException;
}
