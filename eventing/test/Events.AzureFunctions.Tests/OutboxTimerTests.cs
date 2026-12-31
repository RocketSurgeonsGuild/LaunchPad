using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureFunctions;

namespace Events.AzureFunctions.Tests;

/// <summary>
///     The function sends every outbox of the application, which leaves it to the function.
/// </summary>
public class OutboxTimerTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_Every_Outbox_And_Clean_Every_Inbox()
    {
        var (launches, rockets, inbox) = (new Outbox(), new Outbox(), new Inbox());
        using var host = await Build(services => services.AddSingleton<IOutboxSender>(launches).AddSingleton<IOutboxSender>(rockets).AddSingleton<IInboxCleaner>(inbox));

        await ActivatorUtilities.CreateInstance<OutboxTimer>(host.Services).RunAsync(new TimerInfo(), Cancellation);

        await launches.Runs.Should().BeEqualTo(1);
        await rockets.Runs.Should().BeEqualTo(1);
        await inbox.Runs.Should().BeEqualTo(1);
    }

    // A run that failed is one Azure Functions reports, and doesn't keep the other outboxes from being sent.
    [Test]
    public async Task Should_Fail_When_An_Outbox_Does_And_Send_The_Others()
    {
        var (rockets, inbox) = (new Outbox(), new Inbox());
        var timer = new OutboxTimer([new Outbox { Error = new TimeoutException("The database is away.") }, rockets], [inbox]);

        await Assert.That(() => timer.RunAsync(new TimerInfo(), Cancellation)).Throws<TimeoutException>();
        await rockets.Runs.Should().BeEqualTo(1);
        await inbox.Runs.Should().BeEqualTo(1);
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
        var timer = new OutboxTimer(outboxes, []);

        if (fails) await Assert.That(() => timer.RunAsync(new TimerInfo(), stopping.Token)).Throws<TimeoutException>();
        else await timer.RunAsync(new TimerInfo(), stopping.Token);
    }

    [Test]
    public async Task Should_Not_Send_In_The_Background()
    {
        using var host = await Build(_ => { });

        await host.Services.GetRequiredService<IOptions<OutboxOptions>>().Value.SendInBackground.Should().BeFalse();
        await host.Services.GetRequiredService<IOptions<InboxOptions>>().Value.CleanInBackground.Should().BeFalse();
    }

    [Test]
    public async Task Should_Send_In_The_Background_Too_When_The_Application_Says_So()
    {
        using var host = await Build(services => services.Configure<OutboxOptions>(options => options.SendInBackground = true).Configure<InboxOptions>(options => options.CleanInBackground = true));

        await host.Services.GetRequiredService<IOptions<OutboxOptions>>().Value.SendInBackground.Should().BeTrue();
        await host.Services.GetRequiredService<IOptions<InboxOptions>>().Value.CleanInBackground.Should().BeTrue();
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

        public Task CleanAsync(CancellationToken cancellationToken)
        {
            Runs++;
            return Task.CompletedTask;
        }

        string IInboxCleaner.Inbox => "test";

        Task IInboxCleaner.VerifyAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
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
}
