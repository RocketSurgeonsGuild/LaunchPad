using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Events.AzureServiceBus.Tests.Broker;

namespace Events.AzureServiceBus.Tests;

/// <summary>What the other tests take for granted of the broker they run on.</summary>
public class FakeServiceBusTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // The client asks for the next message while the broker still writes the last one, and then waits without another word.
    [Test]
    public async Task Should_Deliver_What_Comes_After_A_Client_That_Answered_Before_A_Write_Was_Over()
    {
        using var broker = new FakeServiceBus();
        var administration = new ServiceBusAdministrationClient(broker.AdministrationConnectionString);
        await administration.CreateTopicAsync("RocketLaunched", Cancellation);
        await administration.CreateSubscriptionAsync("RocketLaunched", "launch-control", Cancellation);
        // A connection for each, as the broker reads nothing on one while it answers there.
        await using var sending = new ServiceBusClient(broker.ConnectionString);
        await using var receiving = new ServiceBusClient(broker.ConnectionString);
        var sender = sending.CreateSender("RocketLaunched");
        var receiver = receiving.CreateReceiver("RocketLaunched", "launch-control");
        broker.WriteLasts = TimeSpan.FromMilliseconds(50);

        var (first, second) = (Receive(), Receive());
        await sender.SendMessageAsync(new("{}") { MessageId = "1" }, Cancellation);
        await ( await Task.WhenAny(first, second) ).WaitAsync(Cancellation);
        var third = Receive();
        await sender.SendMessageAsync(new("{}") { MessageId = "2" }, Cancellation);
        await sender.SendMessageAsync(new("{}") { MessageId = "3" }, Cancellation);

        await ( await Task.WhenAll(first, second, third) ).Should().BeEquivalentTo(["1", "2", "3"]);

        // None when it doesn't come, which is much later than any does.
        async Task<string?> Receive() => ( await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10), Cancellation) )?.MessageId;
    }
}
