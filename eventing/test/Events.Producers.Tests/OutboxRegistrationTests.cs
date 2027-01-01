using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>Every event host of a DbContext registers the outbox, so an application with several of them does it more than once.</summary>
public class OutboxRegistrationTests
{
    [Test]
    public async Task Should_Register_An_Outbox_Once()
    {
        var services = Services();

        await services.TryAddOutbox("launches", _ => new MemoryOutbox()).Should().BeTrue();
        await services.TryAddOutbox("launches", _ => throw new InvalidOperationException("not this one")).Should().BeFalse();

        await using var provider = services.BuildServiceProvider();
        await provider.GetServices<IOutboxSender>().Select(sender => sender.Outbox).Should().BeEquivalentTo(["launches"]);
        await provider.GetServices<IRefusedEvents>().Should().HaveSingleItem();
        await provider.GetServices<IHostedService>().Select(service => service.GetType()).Should().BeEquivalentTo([typeof(OutboxMonitorService), typeof(OutboxBackgroundService)]);
        // An application picks the checks of an endpoint by their tags.
        await provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations.Single().Tags.Should().BeEquivalentTo(["events", "outbox"]);
    }

    // Two outboxes share the services that look after all of them.
    [Test]
    public async Task Should_Register_Each_Outbox_Of_An_Application()
    {
        var services = Services();

        await services.TryAddOutbox("launches", _ => new MemoryOutbox()).Should().BeTrue();
        await services.TryAddOutbox("rockets", _ => new MemoryOutbox()).Should().BeTrue();

        await using var provider = services.BuildServiceProvider();
        await provider.GetServices<IOutboxSender>().Select(sender => sender.Outbox).Should().BeEquivalentTo(["launches", "rockets"]);
        // Each by its key, and the same ones together.
        await provider.GetServices<IRefusedEvents>().Should().BeEquivalentTo([provider.GetRequiredKeyedService<IRefusedEvents>("launches"), provider.GetRequiredKeyedService<IRefusedEvents>("rockets")]);
        await provider.GetServices<IHostedService>().Select(service => service.GetType()).Should().BeEquivalentTo([typeof(OutboxMonitorService), typeof(OutboxBackgroundService)]);
        await provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations.Select(check => check.Name).Distinct().Count().Should().BeEqualTo(2);
    }

    // The first one that says how an event is sent stays. An event is another one in another outbox, of another host and by another name.
    [Test]
    public async Task Should_Register_A_Route_Once()
    {
        var services = Services();
        var broker = new MemoryBroker();

        await services.TryAddOutboxRoute("launches", new("Host", "Launched"), _ => broker).Should().BeTrue();
        await services.TryAddOutboxRoute("launches", new("Host", "Launched"), _ => new MemoryBroker()).Should().BeFalse();
        await services.TryAddOutboxRoute("rockets", new("Host", "Launched"), _ => broker).Should().BeTrue();
        await services.TryAddOutboxRoute("launches", new("Other", "Launched"), _ => broker).Should().BeTrue();
        await services.TryAddOutboxRoute("launches", new("Host", "Held"), _ => broker).Should().BeTrue();

        await using var provider = services.BuildServiceProvider();
        var registrations = provider.GetServices<OutboxRegistration>().ToArray();
        await registrations.Length.Should().BeEqualTo(4);
        await registrations.Select(registration => registration.Sender(provider)).Distinct().Single().Should().BeSameReferenceAs(broker);
    }

    // With what an application has besides: keyed services have no instance that can be asked for.
    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddKeyedSingleton("launches", new object());
        services.AddKeyedScoped<MemoryBroker>("rockets");
        return services;
    }
}
