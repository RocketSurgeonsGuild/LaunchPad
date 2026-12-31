using System.Diagnostics;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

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
        using var spans = new Spans();
        using var request = Request();
        var pusher = new Pusher();

        await Publish(pusher);

        var publish = spans.Of(request.TraceId).Single();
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
        using var spans = new Spans();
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

    // The names of OpenTelemetry's conventions for messaging, which dashboards and alerts ask for.
    [Test]
    public async Task Should_Say_What_Was_Published_And_Sent_In_The_Conventional_Tags()
    {
        using var spans = new Spans();
        using var request = Request();
        var pusher = new Pusher();
        await Publish(pusher);
        var pushed = pusher.Pushed!;

        using var push = SendingInstrumentation.StartSend("signalr", "/launches", "launched", pushed);
        using var send = SendingInstrumentation.StartSend("servicebus", "rockets", new() { Id = "7", Name = "held", Time = default, Content = default, TraceParent = pushed.TraceParent, TraceState = pushed.TraceState });

        await Tags(spans.Of(request.TraceId).Single(span => span.Kind == ActivityKind.Producer))
             .Should()
             .BeEquivalentTo(["messaging.operation.name=publish", "messaging.operation.type=create", $"messaging.message.id={pushed.Id}", $"launchpad.event.type={typeof(Launched).FullName}"]);
        await Tags(push!)
             .Should()
             .BeEquivalentTo(["messaging.system=signalr", "messaging.operation.name=send", "messaging.operation.type=send", "messaging.destination.name=/launches", $"messaging.message.id={pushed.Id}"]);
        await Tags(send!)
             .Should()
             .BeEquivalentTo(["messaging.system=servicebus", "messaging.operation.name=send", "messaging.operation.type=send", "messaging.destination.name=rockets", "messaging.message.id=7"]);
        await send!.DisplayName.Should().BeEqualTo("send held");
        await send.ParentId.Should().BeEqualTo(pushed.TraceParent);
        await send.TraceStateString.Should().BeEqualTo("vendor=1");

        static IEnumerable<string> Tags(Activity span) => span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}");
    }

    [Test]
    public async Task Should_Record_A_Publish_That_Fails()
    {
        using var spans = new Spans();
        using var request = Request();

        await Assert.That(async () => await Publish(new Pusher(new InvalidOperationException("no JSON metadata")))).Throws<InvalidOperationException>();

        var publish = spans.Of(request.TraceId).Single();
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
}
