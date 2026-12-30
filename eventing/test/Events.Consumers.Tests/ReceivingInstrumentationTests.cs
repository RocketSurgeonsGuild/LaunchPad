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
}
