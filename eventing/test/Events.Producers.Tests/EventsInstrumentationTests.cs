using System.Collections.Concurrent;
using System.Diagnostics;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>
///     An event carries the trace it was published in, and what sends it is part of that trace, whenever it does. TUnit listens to every
///     activity source, so what happens when nothing does can't be tested here.
/// </summary>
[NotInParallel(nameof(EventsInstrumentationTests))]
public class EventsInstrumentationTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Make_A_Publish_A_Span_Of_The_Trace_It_Is_In()
    {
        using var spans = new Spans(EventsInstrumentation.Name);
        using var request = Request();
        var pusher = new Pusher();

        await Publish(pusher);

        var publish = spans.Of(request).Single();
        await publish.DisplayName.Should().BeEqualTo("publish Launched");
        await publish.Kind.Should().BeEqualTo(ActivityKind.Producer);
        await publish.ParentSpanId.Should().BeEqualTo(request.SpanId);
        await publish.GetTagItem("messaging.message.id").Should().BeEqualTo(pusher.Pushed!.Id);
        await pusher.Pushed.TraceParent.Should().BeEqualTo(publish.Id);
        await pusher.Pushed.TraceState.Should().BeEqualTo("vendor=1");
        await Activity.Current.Should().BeSameReferenceAs(request);
    }

    // As an outbox does, which sends an event after its request has ended and while something else is running.
    [Test]
    public async Task Should_Keep_An_Event_Sent_Later_In_The_Trace_Of_Its_Publish()
    {
        using var spans = new Spans(EventsInstrumentation.Name);
        var pusher = new Pusher();
        ActivityTraceId trace;
        using (var request = Request())
        {
            trace = request.TraceId;
            await Publish(pusher);
        }

        using var background = new Activity("background").Start();
        using var send = SendingInstrumentation.StartSend("test", "somewhere", "launched", pusher.Pushed!);

        await send!.TraceId.Should().BeEqualTo(trace);
        await send.ParentId.Should().BeEqualTo(pusher.Pushed!.TraceParent);
        await send.TraceStateString.Should().BeEqualTo("vendor=1");
        await send.DisplayName.Should().BeEqualTo("send launched");
        await send.Kind.Should().BeEqualTo(ActivityKind.Client);
    }

    [Test]
    public async Task Should_Record_A_Publish_That_Fails()
    {
        using var spans = new Spans(EventsInstrumentation.Name);
        using var request = Request();

        await Assert.That(async () => await Publish(new Pusher(new InvalidOperationException("no JSON metadata")))).Throws<InvalidOperationException>();

        var publish = spans.Of(request).Single();
        await publish.Status.Should().BeEqualTo(ActivityStatusCode.Error);
        await publish.GetTagItem("error.type").Should().BeEqualTo("System.InvalidOperationException");
        await publish.Events.Single().Name.Should().BeEqualTo("exception");
    }

    private static Activity Request() => new Activity("request") { TraceStateString = "vendor=1", ActivityTraceFlags = ActivityTraceFlags.Recorded }.SetIdFormat(ActivityIdFormat.W3C).Start();

    private static async Task Publish(Pusher pusher)
    {
        await using var services = new ServiceCollection().AddLaunchPadEvents().AddSingleton<IEventPusher<Launched>>(pusher).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
    }

    private sealed record Launched(string Pad);

    private sealed class Pusher(Exception? failure = null) : IEventPusher<Launched>
    {
        public PublishedEvent<Launched>? Pushed { get; private set; }

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            if (failure is { }) throw failure;
            Pushed = published;
            return ValueTask.CompletedTask;
        }
    }

    // Listeners are the process's, so a test looks only at the spans of its own trace.
    private sealed class Spans : IDisposable
    {
        private readonly ConcurrentQueue<Activity> _ended = new();
        private readonly ActivityListener _listener;

        public Spans(string source)
        {
            _listener = new()
            {
                ShouldListenTo = z => z.Name == source,
                Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _ended.Enqueue,
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public IEnumerable<Activity> Of(Activity request) => _ended.Where(z => z.TraceId == request.TraceId);

        public void Dispose() => _listener.Dispose();
    }
}
