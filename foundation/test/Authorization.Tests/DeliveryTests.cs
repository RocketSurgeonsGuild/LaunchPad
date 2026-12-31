using Idempotency.Tests;

using Keryx;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>A request only LaunchPad delivers runs where it was delivered, and nowhere else.</summary>
public class DeliveryTests
{
    private static async Task IsRefused(Application application, IServiceProvider scope, OnPaymentSettled.Message message)
    {
        var before = application.Handled;
        await Assert.That(async () => await scope.GetRequiredService<ISender>().Send(message)).Throws<NotAuthorizedException>();
        await application.Handled.Should().BeEqualTo(before);
        await application.Log.Messages[^1].Level.Should().BeEqualTo(LogLevel.Error);
        await application.Log.Messages[^1].Text.Should().Contain("not_delivered");
    }

    [Test]
    public async Task Should_Run_Exactly_The_Delivered_Request_In_Its_Scope()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(null);
        var message = new OnPaymentSettled.Message(1);
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;

        await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(message) ).Should().BeEqualTo("nobody");
        // An equal one, a copy, and another.
        await IsRefused(application, scope.ServiceProvider, new(1));
        await IsRefused(application, scope.ServiceProvider, message with { });
        await IsRefused(application, scope.ServiceProvider, new(2));

        await using var other = application.Scope(null);
        await IsRefused(application, other.ServiceProvider, message);
        other.ServiceProvider.GetRequiredService<Deliveries>().Delivered = new OnPaymentSettled.Message(1);
        await IsRefused(application, other.ServiceProvider, message);
    }

    [Test]
    public async Task Should_Refuse_A_Delivered_Request_Whoever_Sends_It()
    {
        await using var application = await Application.Create();
        await using var scope = application.Scope(Callers.WithScopes("rockets:write"));
        await IsRefused(application, scope.ServiceProvider, new(1));
    }

    [Test]
    public async Task Should_Refuse_Every_Delivery_When_Nothing_Says_What_Was_Delivered()
    {
        await using var application = await Application.Create(services => services.RemoveAll<IDeliveries>());
        await using var scope = application.Scope(null);
        var message = new OnPaymentSettled.Message(1);
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;
        await IsRefused(application, scope.ServiceProvider, message);
    }

    [Test]
    public async Task Should_Refuse_A_Delivery_Once_Its_Scope_Is_Disposed()
    {
        await using var application = await Application.Create();
        var scope = application.Scope(null);
        var message = new OnPaymentSettled.Message(1);
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        await sender.Send(message);
        await scope.DisposeAsync();
        await Assert.That(async () => await sender.Send(message)).Throws<NotAuthorizedException>();
        await application.Handled.Should().BeEqualTo(1);
    }

    private static async Task<string> Deliver(Application application, OnLaunchScrubbed.Message message)
    {
        // The provider knows a user, who has nothing to do with the delivery.
        await using var scope = application.Scope(Callers.WithScopes("rockets:write"));
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;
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
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;

        await ( await sender.Send(message) ).Should().BeEqualTo("nobody");
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value as Unauthorized ).Should().NotBeNull();
    }

    /// <summary>A delivery that names no service is known to have no user, so the key is nobody's, and with a service it is the service's.</summary>
    [Test]
    public async Task Should_Keep_The_Answers_Of_What_The_Handler_Of_A_Delivery_Sends()
    {
        var store = new RecordingStore();
        await using var application = await Application.Create(services => services.AddSingleton<IIdempotencyStore>(store));
        var request = new SaveNote.Request("Ready to launch") { Key = "note-1", };

        var nobodys = await Save(new OnPaymentSettled.Message(1));
        await nobodys.By.Should().BeEqualTo("nobody");
        // Another delivery of the event.
        await ( await Save(new OnPaymentSettled.Message(1)) ).Should().BeEqualTo(nobodys);
        await ( await Save(new OnLaunchScrubbed.Message(Writes: false)) ).By.Should().BeEqualTo("scrubber");
        await store.Entries.Count.Should().BeEqualTo(2);

        async Task<Note> Save<TMessage>(TMessage message) where TMessage : IRequest<string>, IDeliveredRequest
        {
            await using var scope = application.Scope(Callers.Named("alice"));
            scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;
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
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(async () => await sender.Send(message))));

        await answers.Distinct().Single().Should().BeEqualTo("scrubber: Launch");
    }

    // Not a user, nor another service: a scope is given a caller once.
    [Test]
    public async Task Should_Refuse_A_Delivery_In_A_Scope_That_Has_A_Caller()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("watcher", "rockets:write"));
        var message = new OnLaunchScrubbed.Message(Writes: true);
        scope.ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;

        await Assert.That(async () => await scope.ServiceProvider.GetRequiredService<ISender>().Send(message)).Throws<NotAuthorizedException>();
        await application.Handled.Should().BeEqualTo(0);
        await application.Log.Messages.Single().Level.Should().BeEqualTo(LogLevel.Error);
        await application.Log.Messages.Single().Text.Should().Contain("caller_already_given");
    }

    [Test]
    public async Task Should_Not_Give_A_Scope_A_Second_Caller()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("watcher"));
        var guard = scope.ServiceProvider.GetRequiredService<AccessGuard>();

        await guard.TryGive(_ => new(Callers.WithScopes("rockets:write"))).Should().BeFalse();
        await ( await guard.CallerAsync(default) )!.Identity!.Name.Should().BeEqualTo("watcher");
    }
}
