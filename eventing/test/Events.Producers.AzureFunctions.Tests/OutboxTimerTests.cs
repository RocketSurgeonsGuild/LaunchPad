using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions.Joints;

namespace Events.Producers.AzureFunctions.Tests;

/// <summary>
///     The function sends every outbox of the application, which leaves it to the function.
/// </summary>
public class OutboxTimerTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_Every_Outbox()
    {
        var (launches, rockets) = (new Outbox(), new Outbox());
        using var host = await Build(services => services.AddSingleton<IOutboxSender>(launches).AddSingleton<IOutboxSender>(rockets));

        await ActivatorUtilities.CreateInstance<OutboxTimer>(host.Services).RunAsync(new TimerInfo(), Cancellation);

        await launches.Runs.Should().BeEqualTo(1);
        await rockets.Runs.Should().BeEqualTo(1);
    }

    // A run that failed is one Azure Functions reports, and doesn't keep the other outboxes from being sent.
    [Test]
    public async Task Should_Fail_When_An_Outbox_Does_And_Send_The_Others()
    {
        var rockets = new Outbox();
        var timer = new OutboxTimer([new Outbox { Error = new TimeoutException("The database is away.") }, rockets]);

        await Assert.That(() => timer.RunAsync(new TimerInfo(), Cancellation)).Throws<TimeoutException>();
        await rockets.Runs.Should().BeEqualTo(1);
    }

    // What is left waits for the next run. A failure of the database is still one.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Fail_When_The_Application_Stops(bool fails)
    {
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();
        Outbox[] outboxes = [new() { Error = new OperationCanceledException(stopping.Token) }, new() { Error = fails ? new TimeoutException("The database is away.") : null }];
        var timer = new OutboxTimer(outboxes);

        if (fails) await Assert.That(() => timer.RunAsync(new TimerInfo(), stopping.Token)).Throws<TimeoutException>();
        else await timer.RunAsync(new TimerInfo(), stopping.Token);
    }

    // What was sent isn't there any more, and the number has to last until the next run.
    [Test]
    [Arguments(null, 60)]
    [Arguments(5, 5)]
    public async Task Should_Count_What_Is_Left(int? minutes, int next)
    {
        var (outbox, monitor) = (new Outbox(), new Monitor());
        monitor.Before = () => outbox.Runs;
        var last = new DateTime(2026, 12, 30, 9, 0, 0, DateTimeKind.Utc);
        var timer = new TimerInfo { ScheduleStatus = minutes is { } interval ? new() { Last = last, Next = last.AddMinutes(interval) } : new() { Next = last } };

        await new OutboxTimer([outbox], monitor).RunAsync(timer, Cancellation);

        await monitor.Measured.Should().BeEquivalentTo([(1, TimeSpan.FromMinutes(next))]);
    }

    // Whatever the options say, and whether the event hosts are registered before the joint or after it.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Have_No_Background_Service(bool first)
    {
        var services = new ServiceCollection();
        services.Configure<OutboxOptions>(options => options.SendInBackground = true);
        if (first) services.TryAddOutbox("launches", _ => throw new NotSupportedException());
        new OutboxTimerJoint().Register(null!, services);
        if (!first) services.TryAddOutbox("launches", _ => throw new NotSupportedException());
        services.TryAddOutbox("rockets", _ => throw new NotSupportedException());

        await services.Where(service => service.ServiceType == typeof(IHostedService)).Should().BeEmpty();
        await services.Count(service => service.ServiceType == typeof(IOutboxSender)).Should().BeEqualTo(2);
        await services.Count(service => service.ServiceType == typeof(IOutboxMonitor)).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Run_The_Joint_In_An_Application()
    {
        using var host = await Build(services => services.TryAddOutbox("launches", _ => throw new NotSupportedException()));

        await host.Services.GetServices<IHostedService>().Select(service => service.GetType().Name).Where(name => name.StartsWith("Outbox", StringComparison.Ordinal)).Should().BeEmpty();
    }

    private static async Task<IHost> Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateApplicationBuilder();
        configure(builder.Services);
        return await builder.ConfigureDovetail(Cancellation);
    }

    private sealed class Outbox : IOutboxSender
    {
        public int Runs { get; private set; }

        public Exception? Error { get; init; }

        public Task SendAllAsync(CancellationToken cancellationToken)
        {
            Runs++;
            return Error is { } error ? Task.FromException(error) : Task.CompletedTask;
        }

        string IOutboxSender.Outbox => "test";

        Task IOutboxSender.VerifyAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        Task<TimeSpan> IOutboxSender.SendBatchAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        Task IOutboxSender.ReleaseAsync() => throw new NotSupportedException();
    }

    private sealed class Monitor : IOutboxMonitor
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
