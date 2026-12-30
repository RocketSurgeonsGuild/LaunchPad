using System.ComponentModel;
using System.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The span of each delivery of an event to an application that handles it. It belongs to the activity source of
///     <see cref="EventsInstrumentation" />.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ReceivingInstrumentation
{
    /// <summary>
    ///     Starts the span of handling one delivery of an event, in the trace the event was published in. A transport calls it, and runs the
    ///     handler while the span is current, so what the handler does is in that trace too.
    /// </summary>
    /// <remarks>
    ///     A span the broker's own client has started already is the parent when it is in the event's trace, and linked when it isn't. An event
    ///     that carries no usable trace starts a new one. When nothing listens there is still an activity, which records nothing but carries
    ///     the trace on to the requests the handler sends and the events it publishes.
    /// </remarks>
    /// <param name="system">The transport, as <c>messaging.system</c>.</param>
    /// <param name="destination">What the event was sent to, as <c>messaging.destination.name</c>.</param>
    /// <param name="subscription">What it was received from, as <c>messaging.destination.subscription.name</c>.</param>
    /// <param name="eventName">The name on the wire of the event the subscription is for.</param>
    /// <param name="incoming">The delivery.</param>
    /// <returns>The span, which the caller disposes.</returns>
    public static Activity StartProcess(string system, string destination, string subscription, string eventName, IncomingEvent incoming)
    {
        ArgumentNullException.ThrowIfNull(incoming);

        var name = $"process {eventName}";
        var current = Activity.Current is { IdFormat: ActivityIdFormat.W3C } running ? running.Context : default;
        var traced = ActivityContext.TryParse(incoming.TraceParent, incoming.TraceState, true, out var published);
        var apart = traced && current.TraceId != published.TraceId;
        var parent = apart ? published : current;
        var span = EventsInstrumentation.ActivitySource.StartActivity(
            ActivityKind.Consumer,
            parent,
            [
                new("messaging.system", system),
                new("messaging.operation.name", "process"),
                new("messaging.operation.type", "process"),
                new("messaging.destination.name", destination),
                new("messaging.destination.subscription.name", subscription),
                new("messaging.message.id", incoming.Id),
                new($"messaging.{system}.message.delivery_count", incoming.DeliveryCount),
            ],
            apart && current != default ? [new(current)] : null,
            name: name
        );
        if (span is { }) return span;

        var carrier = new Activity(name).SetIdFormat(ActivityIdFormat.W3C);
        if (parent != default)
        {
            carrier.SetParentId(parent.TraceId, parent.SpanId, parent.TraceFlags);
            carrier.TraceStateString = parent.TraceState;
        }

        return carrier.Start();
    }

    /// <summary>
    ///     Records on the span of a delivery what became of the event. Anything but <see cref="Done" /> marks the span as failed.
    /// </summary>
    /// <param name="activity">The span <see cref="StartProcess" /> started.</param>
    /// <param name="outcome">What the handler answered.</param>
    public static void SetOutcome(Activity activity, Outcome outcome)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var (name, reason) = outcome.Value switch
        {
            Done => ("done", null),
            Retry retry => ("retry", retry.Reason ?? "The handler asked for the event to be delivered again."),
            Reject reject => ("reject", reject.Description is { Length: > 0 } description ? $"{reject.Reason}: {description}" : reject.Reason),
            _ => ("none", "The handler answered no outcome."),
        };
        activity.SetTag("launchpad.event.outcome", name);
        // An exception has said more already.
        if (reason is { } && activity.Status is not ActivityStatusCode.Error) activity.SetStatus(ActivityStatusCode.Error, reason);
    }

    /// <summary>
    ///     Records on the span of a delivery that the event was handled before, so an inbox skipped it (<c>launchpad.event.repeated</c>). The
    ///     answer, <see cref="Done" />, doesn't tell it from an event that was handled now.
    /// </summary>
    /// <param name="activity">The span that is current, which is the delivery's or one below it.</param>
    public static void SetRepeated(Activity? activity)
    {
        for (; activity is { }; activity = activity.Parent)
        {
            if (activity is not { Kind: ActivityKind.Consumer, Source.Name: EventsInstrumentation.Name }) continue;
            activity.SetTag("launchpad.event.repeated", true);
            return;
        }
    }
}
