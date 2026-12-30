using System.Net;

namespace Sample.AppHost.Tests;

[NeedsDocker]
[ClassDataSource<EventsSampleApplication>(Shared = SharedType.PerTestSession)]
public class EventsSampleTests(EventsSampleApplication application)
{
    [Test]
    [Timeout(60_000)]
    public async Task Should_Push_A_Launch_To_The_Browser(CancellationToken cancellationToken)
    {
        using var page = await application.OpenPage(cancellationToken);
        using var launchControl = application.CreateClient("launch-control");

        using var response = await launchControl.PostAsJsonAsync("/api/launches", new { rocket = "Vanguard", pad = "39A" }, cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);
        var launch = ( await response.Content.ReadFromJsonAsync<Launched>(cancellationToken) )!;

        var push = await page.Pushes(cancellationToken).FirstAsync(tracked => tracked.Rocket == "Vanguard", cancellationToken);
        await push.LaunchId.Should().BeEqualTo(launch.Id);
        await push.Station.Should().BeEqualTo("Merritt Island");
        // A page that opens now has it too.
        await ( await page.List(cancellationToken) ).Should().Contain(tracked => tracked.LaunchId == launch.Id);
    }

    [Test]
    [Timeout(60_000)]
    public async Task Should_Handle_A_Repeated_Delivery_Once(CancellationToken cancellationToken)
    {
        using var page = await application.OpenPage(cancellationToken);

        await application.Run("send-twice", cancellationToken);
        await application.WaitForLog("tracking", "was handled before", cancellationToken);
        // A push after the second delivery, so whatever that one would have pushed has come before it.
        using var launchControl = application.CreateClient("launch-control");
        using var response = await launchControl.PostAsJsonAsync("/api/launches", new { rocket = "Vostok", pad = "39A" }, cancellationToken);

        var pushes = await page.Pushes(cancellationToken)
                               .TakeWhile(tracked => tracked.Rocket != "Vostok")
                               .Where(tracked => tracked.Rocket == "Soyuz")
                               .ToListAsync(cancellationToken);
        await pushes.Count.Should().BeEqualTo(1);
        await ( await page.List(cancellationToken) ).Count(tracked => tracked.LaunchId == pushes[0].LaunchId).Should().BeEqualTo(1);
    }

    [Test]
    [Timeout(60_000)]
    public async Task Should_Try_Again_Until_The_Rocket_Is_In_Sight(CancellationToken cancellationToken)
    {
        using var page = await application.OpenPage(cancellationToken);
        var before = DateTimeOffset.UtcNow;

        await application.Run("launch-late", cancellationToken);

        var push = await page.Pushes(cancellationToken).FirstAsync(tracked => tracked.Rocket == "Europa", cancellationToken);
        await push.Station.Should().BeEqualTo("Dongara");
        await ( push.TrackedAt - before ).Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(5));
    }

    [Test]
    [Timeout(60_000)]
    public async Task Should_Reject_A_Launch_No_Station_Tracks(CancellationToken cancellationToken)
    {
        await application.Run("launch-unknown", cancellationToken);

        await ( await application.WaitForLog("tracking", "UnknownPad", cancellationToken) ).Should().Contain("dead-letter");
    }

    [Test]
    [Arguments("launch-control", "/asyncapi/internal.json", "rocket.launched")]
    [Arguments("tracking", "/asyncapi/internal.json", "rocket.launched")]
    [Arguments("tracking", "/asyncapi/public-v1.json", "rocket.tracked")]
    [Arguments("tracking", "/", "tracking.js")]
    [Arguments("tracking", "/scalar/", "asyncapi/public-v1.json")]
    [Timeout(60_000)]
    public async Task Should_Serve(string service, string path, string text, CancellationToken cancellationToken)
    {
        using var client = application.CreateClient(service);

        await ( await client.GetStringAsync(path, cancellationToken) ).Should().Contain(text);
    }

    private sealed record Launched(Guid Id);
}
