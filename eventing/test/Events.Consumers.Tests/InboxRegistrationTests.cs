using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Validation;

namespace Events.Consumers.Tests;

/// <summary>Every event host of a DbContext registers the inbox, and every subscription its event, so an application does both more than once.</summary>
public class InboxRegistrationTests
{
    [Test]
    public async Task Should_Register_Each_Inbox_Once()
    {
        var services = Services();

        await services.TryAddInbox("launches", _ => new Store()).Should().BeTrue();
        await services.TryAddInbox("launches", _ => throw new InvalidOperationException("not this one")).Should().BeFalse();
        await services.TryAddInbox("rockets", _ => new Store()).Should().BeTrue();

        await using var provider = services.BuildServiceProvider();
        await provider.GetServices<IInboxCleaner>().Select(cleaner => cleaner.Inbox).Should().BeEquivalentTo(["launches", "rockets"]);
        await provider.GetServices<IHostedService>().Select(service => service.GetType()).Should().BeEquivalentTo([typeof(InboxMonitorService), typeof(InboxBackgroundService)]);
    }

    // A second validator would check the rules of the event twice, and report each failure twice.
    [Test]
    public async Task Should_Validate_A_Received_Event_Once()
    {
        var services = Services();

        services.AddReceivedEvent<Launched, OnLaunched.Message>().AddReceivedEvent<Launched, OnLaunched.Message>().AddReceivedEvent<Scrubbed, OnScrubbed.Message>();

        await services.Count(service => service.ServiceType == typeof(IValidator<OnLaunched.Message>)).Should().BeEqualTo(1);
        await services.Count(service => service.ServiceType == typeof(IValidator<OnScrubbed.Message>)).Should().BeEqualTo(1);
    }

    // Exactly as many as it deletes at once can have more behind them, and fewer can't.
    [Test]
    [Arguments(0, 1)]
    [Arguments(99, 1)]
    [Arguments(100, 2)]
    [Arguments(101, 2)]
    [Arguments(200, 3)]
    public async Task Should_Delete_Until_A_Batch_Is_Not_Full(int old, int batches)
    {
        var store = new Store { Old = old };
        var cleaner = new InboxCleaner("launches", store, new() { Retention = TimeSpan.FromDays(2) });

        await cleaner.CleanAsync(TestContext.Current!.Execution.CancellationToken);

        await store.Old.Should().BeEqualTo(0);
        await store.Asked.Should().BeEquivalentTo(Enumerable.Repeat((TimeSpan.FromDays(2), 100), batches));
    }

    // With what an application has besides: keyed services have no instance that can be asked for.
    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton("launches", new object());
        services.AddKeyedScoped<Store>("rockets");
        return services;
    }

    private sealed class Store : IInboxStore
    {
        public int Old { get; set; }

        public List<(TimeSpan Retention, int Count)> Asked { get; } = [];

        public Task VerifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
        {
            Asked.Add((retention, count));
            var deleted = Math.Min(Old, count);
            Old -= deleted;
            return Task.FromResult(deleted);
        }

        public Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
