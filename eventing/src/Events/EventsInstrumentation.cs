using System.ComponentModel;
using System.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The traces of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that
///     sends it adds a span below that (<see cref="SendingInstrumentation" />), and so does each delivery to an application that handles it
///     (<see cref="ReceivingInstrumentation" />). Nothing is recorded until a listener subscribes to <see cref="Name" />, which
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
