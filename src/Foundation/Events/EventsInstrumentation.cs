using System.ComponentModel;
using System.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, and each event host that
///     sends it adds a span below that. Nothing is recorded until a listener subscribes to <see cref="Name" />, which
///     <c>LaunchPadEventsInstrumentationJoint</c> does in an application with OpenTelemetry.
/// </summary>
[PublicAPI]
public static class EventsInstrumentation
{
    /// <summary>
    ///     The name of the activity source.
    /// </summary>
    public const string Name = "Rocket.Surgery.LaunchPad.Events";

    /// <summary>
    ///     The activity source.
    /// </summary>
    public static ActivitySource ActivitySource { get; } = new(Name, typeof(EventsInstrumentation).Assembly.GetName().Version?.ToString());

    /// <summary>
    ///     Starts the span of one event host sending an event. A transport calls it. The span belongs to the publish and not to what is running
    ///     now, so an event that is sent later, or from a background service, stays in the trace of its publish.
    /// </summary>
    /// <param name="system">The transport, as <c>messaging.system</c>.</param>
    /// <param name="destination">What the event is sent to, as <c>messaging.destination.name</c>.</param>
    /// <param name="eventName">The event's name on the wire.</param>
    /// <param name="published">The event.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>The span, or null when nothing listens or the trace isn't sampled.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Activity? StartSend<TEvent>(string system, string destination, string eventName, PublishedEvent<TEvent> published)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(published);
        if (!ActivitySource.HasListeners()) return null;

        _ = ActivityContext.TryParse(published.TraceParent, published.TraceState, out var parent);
        return ActivitySource.StartActivity(
            $"send {eventName}",
            ActivityKind.Client,
            parent,
            [
                new("messaging.system", system),
                new("messaging.operation.name", "send"),
                new("messaging.operation.type", "send"),
                new("messaging.destination.name", destination),
                new("messaging.message.id", published.Id),
            ]
        );
    }

    /// <summary>
    ///     Records on a span that what it describes failed.
    /// </summary>
    /// <param name="activity">The span, if there is one.</param>
    /// <param name="exception">Why.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Fail(Activity? activity, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (activity is null) return;

        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.SetTag("error.type", exception.GetType().FullName);
        activity.AddException(exception);
    }

    internal static Activity? StartPublish(Type eventType, string id) =>
        ActivitySource.StartActivity(
            ActivityKind.Producer,
            tags:
            [
                new("messaging.operation.name", "publish"),
                new("messaging.operation.type", "create"),
                new("messaging.message.id", id),
                new("launchpad.event.type", eventType.FullName),
            ],
            name: $"publish {eventType.Name}"
        );
}
