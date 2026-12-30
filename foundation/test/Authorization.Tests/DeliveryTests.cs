using Keryx;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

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
}
