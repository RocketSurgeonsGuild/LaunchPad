using System.Diagnostics;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Consumers.Tests;

/// <summary>What the span of a delivery says of its outcome.</summary>
public class ReceivingInstrumentationTests
{
    [Test]
    public async Task Should_Mark_The_Span_As_Failed_When_The_Handler_Answers_No_Outcome()
    {
        using var span = new Activity("process launched");

        ReceivingInstrumentation.SetOutcome(span, default);

        await span.GetTagItem("launchpad.event.outcome").Should().BeEqualTo("none");
        await span.Status.Should().BeEqualTo(ActivityStatusCode.Error);
        await span.StatusDescription.Should().BeEqualTo("The handler answered no outcome.");
    }

    // The exception says more than the outcome that is made of it.
    [Test]
    public async Task Should_Keep_What_An_Exception_Said()
    {
        using var span = new Activity("process launched");
        span.SetStatus(ActivityStatusCode.Error, "The pad is closed.");

        ReceivingInstrumentation.SetOutcome(span, new Retry());

        await span.GetTagItem("launchpad.event.outcome").Should().BeEqualTo("retry");
        await span.StatusDescription.Should().BeEqualTo("The pad is closed.");
    }

    // Nobody may be listening, and then there is no span.
    [Test]
    public async Task Should_Say_Why_It_Failed_On_A_Span_If_There_Is_One()
    {
        using var span = new Activity("process launched");
        var closed = new InvalidOperationException("The pad is closed.");

        EventsInstrumentation.Fail(null, closed);
        EventsInstrumentation.Fail(span, closed);

        await span.Status.Should().BeEqualTo(ActivityStatusCode.Error);
        await span.StatusDescription.Should().BeEqualTo("The pad is closed.");
        await span.GetTagItem("error.type").Should().BeEqualTo("System.InvalidOperationException");
    }

    // A library that starts spans with the old IDs says nothing about the trace the delivery belongs to.
    [Test]
    public async Task Should_Stay_In_The_Trace_Of_The_Event_Inside_A_Span_With_An_Old_Id()
    {
        const string Trace = "0af7651916cd43dd8448eb211c80319c";
        using var old = new Activity("old").SetIdFormat(ActivityIdFormat.Hierarchical).Start();

        using var span = ReceivingInstrumentation.StartProcess("test", "launched", "control", "Launched", new() { Id = "1", Content = default, TraceParent = $"00-{Trace}-b7ad6b7169203331-01" });

        await span.TraceId.ToString().Should().BeEqualTo(Trace);
        await span.Links.Should().BeEmpty();
    }
}
