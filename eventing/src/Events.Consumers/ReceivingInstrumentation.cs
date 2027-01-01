using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The span of each delivery of an event to an application that handles it, and the count of deliveries by their outcome
///     (<c>launchpad.events.deliveries</c>) and of those an inbox skipped (<c>launchpad.events.repeats</c>). They belong to the activity source and the meter of
///     <see cref="EventsInstrumentation" />.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ReceivingInstrumentation
{
    private const string OutcomeTag = "launchpad.event.outcome";
    private const string SubscriptionTag = "messaging.destination.subscription.name";

    private static Counter<long> Deliveries { get; } = EventsInstrumentation.Meter.CreateCounter<long>(
        "launchpad.events.deliveries",
        "{delivery}",
        "Deliveries of events to this application, by what became of them."
    );

    private static Counter<long> Repeats { get; } = EventsInstrumentation.Meter.CreateCounter<long>(
        "launchpad.events.repeats",
        "{delivery}",
        "Deliveries of events that an inbox skipped, as they were handled before."
    );

    /// <summary>
    ///     Counts a delivery. A transport calls it once for each, when it knows the outcome.
    /// </summary>
    /// <param name="eventHost">The full name of the event host that receives the event.</param>
    /// <param name="eventName">The name on the wire of the event the subscription is for.</param>
    /// <param name="subscription">What it was received from.</param>
    /// <param name="outcome">What the handler answered.</param>
    public static void RecordDelivery(string eventHost, string eventName, string subscription, Outcome outcome)
    {
        if (!Deliveries.Enabled) return;
        Deliveries.Add(
            1,
            new(EventsInstrumentation.EventHostTag, eventHost),
            new(EventsInstrumentation.EventNameTag, eventName),
            new(SubscriptionTag, subscription),
            new(OutcomeTag, Describe(outcome).Name)
        );
    }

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
                new(SubscriptionTag, subscription),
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

        var (name, reason) = Describe(outcome);
        activity.SetTag(OutcomeTag, name);
        // An exception has said more already.
        if (reason is { } && activity.Status is not ActivityStatusCode.Error) activity.SetStatus(ActivityStatusCode.Error, reason);
    }

    private static (string Name, string? Reason) Describe(Outcome outcome) =>
        outcome.Value switch
        {
            Done => ("done", null),
            Retry retry => ("retry", retry.Reason ?? "The handler asked for the event to be delivered again."),
            Reject reject => ("reject", reject.Description is { Length: > 0 } description ? $"{reject.Reason}: {description}" : reject.Reason),
            _ => ("none", "The handler answered no outcome."),
        };

    /// <summary>
    ///     Counts a delivery that an inbox skipped, as its event was handled before. The transport counts it as done too.
    /// </summary>
    /// <param name="eventName">The name on the wire of the event the subscription is for.</param>
    /// <param name="subscription">What it was received from.</param>
    public static void RecordRepeat(string eventName, string subscription) => Repeats.Add(1, new(EventsInstrumentation.EventNameTag, eventName), new(SubscriptionTag, subscription));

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
