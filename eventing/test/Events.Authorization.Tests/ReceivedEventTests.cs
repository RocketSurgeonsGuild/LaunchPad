using System.Text;

using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Authorization.Tests;

/// <summary>A received event runs because it was delivered, and its handler is the service its type names.</summary>
public class ReceivedEventTests
{
    [Test]
    public async Task Should_Need_No_Rule_And_Run_As_The_Service_It_Names()
    {
        await using var app = await Application.Start();

        await ( await Receive(app, "1") ).Value.Should().BeEqualTo(new Done());

        var orders = app.Services.GetRequiredService<Orders>();
        await orders.Asked.Should().BeEqualTo("payments");
        await orders.Completed!.Value.Value.Should().BeEqualTo(new Completed("payments"));
    }

    // It would be refused the next time too.
    [Test]
    public async Task Should_Reject_An_Event_Whose_Handler_Is_Refused()
    {
        await using var app = await Application.Start();

        await ( ( await Receive(app, "refund") ).Value as Reject )!.Reason.Should().BeEqualTo(RejectReasons.Refused);
        // No service is named, so whatever it sends has no caller.
        await ( ( await EventReceiver.Create<Launched, OnLaunched.Message>(app.Services, "launched", (e, incoming) => new(e) { Id = incoming.Id })
                                     .ReceiveAsync(new() { Id = "1", Name = "launched", Content = """{"pad":"39A"}"""u8.ToArray() }, Application.Cancellation) ).Value as Reject )!.Reason.Should().BeEqualTo(RejectReasons.Refused);
        await app.Services.GetRequiredService<Orders>().Refunded.Should().BeEqualTo(0);
    }

    // The transport delivers it again.
    [Test]
    public async Task Should_Leave_Any_Other_Exception_To_The_Transport()
    {
        await using var app = await Application.Start();
        await Assert.That(async () => await Receive(app, "broken")).Throws<TimeoutException>();
    }

    [Test]
    public async Task Should_Refuse_An_Event_That_Something_Else_Sends()
    {
        using var logs = new TestLogs();
        await using var app = await Application.Start(builder => builder.Logging.AddProvider(logs));
        await using var scope = app.Services.CreateAsyncScope();
        await Assert.That(async () => await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnPaymentSettled.Message(new("1")) { Id = "1" }, Application.Cancellation)).Throws<NotAuthorizedException>();
        await app.Services.GetRequiredService<Orders>().Handled.Should().BeEqualTo(0);
        // And not for the rule it doesn't state.
        await logs.Of(LogLevel.Error).Single().Should().Contain("not_delivered");
    }

    // The inbox sees the exception and rolls back what the handler did, and only then is it a rejection.
    [Test]
    public async Task Should_Let_The_Inbox_Roll_Back_Before_It_Rejects()
    {
        var inbox = new Inbox();
        await using var app = await Application.Start(builder => builder.Services.AddSingleton<IEventInbox<OnPaymentSettled.Message, Outcome>>(inbox));

        await ( ( await Receive(app, "refund") ).Value as Reject )!.Reason.Should().BeEqualTo(RejectReasons.Refused);
        await inbox.Thrown.Should().BeOfType(typeof(NotAuthorizedException));
    }

    private static async Task<Outcome> Receive(WebApplication app, string order)
    {
        var receiver = EventReceiver.Create<PaymentSettled, OnPaymentSettled.Message>(app.Services, "payment.settled", (settled, incoming) => new(settled) { Id = incoming.Id, Subscription = "shop" });
        return await receiver.ReceiveAsync(new() { Id = "1", Name = "payment.settled", Content = Encoding.UTF8.GetBytes($$"""{"order":"{{order}}"}""") }, Application.Cancellation);
    }

    private sealed class Inbox : IEventInbox<OnPaymentSettled.Message, Outcome>
    {
        public string Subscription => "shop";
        public Exception? Thrown { get; private set; }

        public async ValueTask<Outcome> HandleAsync(string eventId, string? source, Func<CancellationToken, ValueTask<Outcome>> handler, CancellationToken cancellationToken)
        {
            try
            {
                return await handler(cancellationToken);
            }
            catch (Exception e)
            {
                Thrown = e;
                throw;
            }
        }
    }
}
