using Idempotency.Tests;

using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>A request LaunchPad delivers states no rule, and runs as the service it names or as nobody.</summary>
public class DeliveryTests
{
    // Nothing asks who sends it: an application that sends one itself runs its own handler.
    [Test]
    public async Task Should_Run_A_Delivered_Request_Without_A_Rule_Whoever_Sends_It()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(null);
        await using var users = application.Scope(Callers.WithScopes("rockets:write"));

        await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnPaymentSettled.Message(1)) ).Should().BeEqualTo("nobody");
        await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnPaymentSettled.Message(2)) ).Should().BeEqualTo("nobody");
        await ( await users.ServiceProvider.GetRequiredService<ISender>().Send(new OnPaymentSettled.Message(1)) ).Should().BeEqualTo("nobody");
        await application.Handled.Should().BeEqualTo(3);
        await application.Log.Messages.Should().BeEmpty();
    }

    private static async Task<string> Deliver(Application application, OnLaunchScrubbed.Message message)
    {
        // The provider knows a user, who has nothing to do with the delivery.
        await using var scope = application.Scope(Callers.WithScopes("rockets:write"));
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(message);
    }

    [Test]
    public async Task Should_Run_The_Handler_As_The_Service_Its_Request_Names()
    {
        await using var application = await Application.Create();
        await ( await Deliver(application, new(Writes: false)) ).Should().BeEqualTo("scrubber: Launch");
        await ( await Deliver(application, new(Writes: true)) ).Should().BeEqualTo("scrubber: Forbidden");
        // The identity isn't passed on to a scope the handler opens.
        await ( await Deliver(application, new(Writes: false, InNewScope: true)) ).Should().BeEqualTo("scrubber: Unauthorized");
        await application.Log.Messages[0].Text.Should().Contain("service:scrubber");
    }

    [Test]
    public async Task Should_Have_No_Caller_In_A_Delivery_That_Names_No_Service()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(Callers.WithScopes("rockets:write"));
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var message = new OnPaymentSettled.Message(1);

        await ( await sender.Send(message) ).Should().BeEqualTo("nobody");
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value as Unauthorized ).Should().NotBeNull();
    }

    /// <summary>A delivery that names no service is known to have no user, so the key is nobody's, and with a service it is the service's.</summary>
    [Test]
    public async Task Should_Keep_The_Answers_Of_What_The_Handler_Of_A_Delivery_Sends()
    {
        var store = new RecordingStore();
        await using var application = await Application.Create(services => services.AddSingleton<IIdempotencyStore>(store));
        var request = new SaveNote.Request("Ready to launch") { IdempotencyKey = new("note-1"), };

        var nobodys = await Save(new OnPaymentSettled.Message(1));
        await nobodys.By.Should().BeEqualTo("nobody");
        // Another delivery of the event.
        await ( await Save(new OnPaymentSettled.Message(1)) ).Should().BeEqualTo(nobodys);
        await ( await Save(new OnLaunchScrubbed.Message(Writes: false)) ).By.Should().BeEqualTo("scrubber");
        await store.Entries.Count.Should().BeEqualTo(2);

        async Task<Note> Save<TMessage>(TMessage message) where TMessage : IRequest<string>, IDeliveredRequest
        {
            await using var scope = application.Scope(Callers.Named("alice"));
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            await sender.Send(message);
            return (Note)( await sender.Send(request) ).Value!;
        }
    }

    [Test]
    public async Task Should_Run_A_Delivered_Request_Again_In_Its_Scope()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(null);
        var message = new OnLaunchScrubbed.Message(Writes: false);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(async () => await sender.Send(message))));

        await answers.Distinct().Single().Should().BeEqualTo("scrubber: Launch");
    }

    // A scope is given a caller once, so one that was opened for a service keeps it.
    [Test]
    public async Task Should_Keep_The_Caller_A_Scope_Was_Given_For_A_Delivery()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("watcher", "rockets:write"));

        var answer = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnLaunchScrubbed.Message(Writes: true));

        await answer.Should().StartWith("watcher: ");
        await application.Handled.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Not_Give_A_Scope_A_Second_Caller()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("watcher"));
        var guard = scope.ServiceProvider.GetRequiredService<AccessGuard>();

        await guard.TryGive(_ => new(Callers.WithScopes("rockets:write"))).Should().BeFalse();
        await ( await guard.AskAsync(default) )!.Identity!.Name.Should().BeEqualTo("watcher");
    }
}
