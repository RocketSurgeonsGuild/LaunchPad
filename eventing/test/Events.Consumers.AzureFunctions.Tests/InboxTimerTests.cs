using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints;

namespace Events.Consumers.AzureFunctions.Tests;

/// <summary>
///     The function cleans every inbox of the application, which leaves it to the function.
/// </summary>
public class InboxTimerTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Clean_Every_Inbox()
    {
        var (launches, rockets) = (new Inbox(), new Inbox());
        using var host = await Build(services => services.AddSingleton<IInboxCleaner>(launches).AddSingleton<IInboxCleaner>(rockets));

        await ActivatorUtilities.CreateInstance<InboxTimer>(host.Services).RunAsync(new TimerInfo(), Cancellation);

        await launches.Runs.Should().BeEqualTo(1);
        await rockets.Runs.Should().BeEqualTo(1);
    }

    // A run that failed is one Azure Functions reports, and doesn't keep the other inboxes from being cleaned.
    [Test]
    public async Task Should_Fail_When_An_Inbox_Does_And_Clean_The_Others()
    {
        var rockets = new Inbox();
        var timer = new InboxTimer([new Inbox { Error = new TimeoutException("The database is away.") }, rockets]);

        await Assert.That(() => timer.RunAsync(new TimerInfo(), Cancellation)).Throws<TimeoutException>();
        await rockets.Runs.Should().BeEqualTo(1);
    }

    // What is left is deleted by the next run. A failure of the database is still one.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Fail_When_The_Application_Stops(bool fails)
    {
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();
        Inbox[] inboxes = [new() { Error = new OperationCanceledException(stopping.Token) }, new() { Error = fails ? new TimeoutException("The database is away.") : null }];
        var timer = new InboxTimer(inboxes);

        if (fails) await Assert.That(() => timer.RunAsync(new TimerInfo(), stopping.Token)).Throws<TimeoutException>();
        else await timer.RunAsync(new TimerInfo(), stopping.Token);
    }

    [Test]
    public async Task Should_Count_What_Is_Left()
    {
        var (inbox, monitor) = (new Inbox(), new Monitor());
        monitor.Before = () => inbox.Runs;
        var last = new DateTime(2026, 12, 30, 9, 0, 0, DateTimeKind.Utc);

        await new InboxTimer([inbox], monitor).RunAsync(new() { ScheduleStatus = new() { Last = last, Next = last.AddHours(6) } }, Cancellation);

        await monitor.Measured.Should().BeEquivalentTo([(1, TimeSpan.FromHours(6))]);
    }

    // Whatever the options say, and whether the event hosts are registered before the joint or after it.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Have_No_Background_Service(bool first)
    {
        var services = new ServiceCollection();
        services.Configure<InboxOptions>(options => options.CleanInBackground = true);
        if (first) services.TryAddInbox("launches", _ => throw new NotSupportedException());
        new InboxTimerJoint().Register(null!, services);
        if (!first) services.TryAddInbox("launches", _ => throw new NotSupportedException());
        services.TryAddInbox("rockets", _ => throw new NotSupportedException());

        await services.Where(service => service.ServiceType == typeof(IHostedService)).Should().BeEmpty();
        await services.Count(service => service.ServiceType == typeof(IInboxCleaner)).Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Run_The_Joint_In_An_Application()
    {
        using var host = await Build(services => services.TryAddInbox("launches", _ => throw new NotSupportedException()));

        await host.Services.GetServices<IHostedService>().Select(service => service.GetType().Name).Where(name => name.StartsWith("Inbox", StringComparison.Ordinal)).Should().BeEmpty();
    }

    private static async Task<IHost> Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateApplicationBuilder();
        configure(builder.Services);
        return await builder.ConfigureDovetail(Cancellation);
    }

    private sealed class Inbox : IInboxCleaner
    {
        public int Runs { get; private set; }

        public Exception? Error { get; init; }

        public Task CleanAsync(CancellationToken cancellationToken)
        {
            Runs++;
            return Error is { } error ? Task.FromException(error) : Task.CompletedTask;
        }

        string IInboxCleaner.Inbox => "test";

        Task IInboxCleaner.VerifyAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Monitor : IInboxMonitor
    {
        public Func<int> Before { get; set; } = () => 0;

        public List<(int Runs, TimeSpan Next)> Measured { get; } = [];

        public Task MeasureAsync(TimeSpan next, CancellationToken cancellationToken)
        {
            Measured.Add((Before(), next));
            return Task.CompletedTask;
        }
    }
}
