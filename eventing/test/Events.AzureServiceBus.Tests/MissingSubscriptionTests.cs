using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>Whatever deploys the namespace creates the subscriptions, and an application can be there first.</summary>
public class MissingSubscriptionTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Receive_Once_The_Subscription_Exists()
    {
        using var broker = new FakeServiceBus();
        var logs = new TestLogs();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Logging.AddProvider(logs);
        builder.Services.Configure<AzureServiceBusOptions>(options => options.ConnectionString = broker.ConnectionString);
        builder.Services.AddAzureServiceBusSubscription("RocketLaunched", "launch-control", "Tests.LaunchEvents", static _ => new Handler());
        using var host = builder.Build();

        await host.StartAsync(Cancellation);
        await Wait.Until(() => logs.Errors.Count > 0, Cancellation);
        await ( logs.Errors[0].Exception is ServiceBusException { Reason: ServiceBusFailureReason.MessagingEntityNotFound } ).Should().BeTrue();
        broker.Subscribe("RocketLaunched", "launch-control");
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await client.CreateSender("RocketLaunched").SendMessageAsync(new("{}") { MessageId = "1" }, Cancellation);

        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await host.StopAsync(Cancellation);
    }

    private sealed class Handler : IEventReceiver
    {
        public ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken) => new(new Done());
    }
}
