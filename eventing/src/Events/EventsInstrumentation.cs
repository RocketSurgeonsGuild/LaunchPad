using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that
///     sends it adds a span below that (<c>SendingInstrumentation</c>), and so does each delivery to an application that handles it
///     (<c>ReceivingInstrumentation</c>). Nothing is recorded or measured until a listener subscribes to
///     <see cref="Name" />, which <c>LaunchPadEventsInstrumentationJoint</c> does in an application with OpenTelemetry.
/// </summary>
[PublicAPI]
public static class EventsInstrumentation
{
    /// <summary>
    ///     The name of the activity source and of the meters.
    /// </summary>
    public const string Name = "Rocket.Surgery.LaunchPad.Events";

    /// <summary>
    ///     The activity source.
    /// </summary>
    public static ActivitySource ActivitySource { get; } = new(Name, Version);

    /// <summary>
    ///     The meter of what is counted when it happens, such as the deliveries of events.
    /// </summary>
    public static Meter Meter { get; } = new(Name, Version);

    /// <summary>
    ///     The name of the tag that says which event host a measurement is about: its full name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public const string EventHostTag = "launchpad.event.host";

    /// <summary>
    ///     The name of the tag that says which event a measurement is about: its name on the wire.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public const string EventNameTag = "launchpad.event.name";

    private static string? Version => typeof(EventsInstrumentation).Assembly.GetName().Version?.ToString();

    /// <summary>
    ///     Makes a meter for what is measured when somebody asks, such as the events that wait in an outbox. It belongs to one application of the
    ///     process, whose services dispose it.
    /// </summary>
    /// <returns>The meter.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Meter CreateMeter() => new(Name, Version);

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
}
