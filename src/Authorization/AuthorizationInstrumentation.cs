using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     The metrics of access rules. The counter <c>launchpad.authorization.refusals</c> counts the refused requests by request, rule and
///     reason. It doesn't say who was refused, which would make a time series for each caller; the log does. A refusal is also an event on the
///     current span.
/// </summary>
/// <remarks>Nothing is recorded until a listener subscribes: <c>AddMeter(AuthorizationInstrumentation.Name)</c> with OpenTelemetry.</remarks>
[PublicAPI]
public static class AuthorizationInstrumentation
{
    /// <summary>
    ///     The name of the meter.
    /// </summary>
    public const string Name = "Rocket.Surgery.LaunchPad.Authorization";

    private const string RequestTag = "launchpad.authorization.request";
    private const string RuleTag = "launchpad.authorization.rule";
    private const string ReasonTag = "launchpad.authorization.reason";

    /// <summary>
    ///     The meter.
    /// </summary>
    public static Meter Meter { get; } = new(Name, typeof(AuthorizationInstrumentation).Assembly.GetName().Version?.ToString());

    private static Counter<long> Refusals { get; } = Meter.CreateCounter<long>(
        "launchpad.authorization.refusals",
        "{request}",
        "Requests that were refused because of who sent them, or because nothing says who may."
    );

    internal static void RecordRefusal(string request, string rule, string reason)
    {
        Refusals.Add(1, new(RequestTag, request), new(RuleTag, rule), new KeyValuePair<string, object?>(ReasonTag, reason));
        Activity.Current?.AddEvent(
            new("launchpad.authorization.refused", tags: new() { { RequestTag, request }, { RuleTag, rule }, { ReasonTag, reason }, })
        );
    }
}
