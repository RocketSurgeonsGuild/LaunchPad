namespace Rocket.Surgery.LaunchPad.Hosting;

/// <summary>
///     RocketSerilogOptions.
/// </summary>
[PublicAPI]
public sealed class LaunchPadLoggingOptions
{
    /// <summary>
    ///     The default console message template
    /// </summary>
    public string ConsoleMessageTemplate { get; set; } =
        "[{Timestamp:HH:mm:ss} {Level:w4}] {Message}{NewLine}{Exception}";

    /// <summary>
    ///     Enable or disable console logging, defaults to enabled
    /// </summary>
    public bool EnableConsoleLogging { get; set; } = true;

    /// <summary>
    ///     The default debug message template
    /// </summary>
    public string DebugMessageTemplate { get; set; } =
        "[{Timestamp:HH:mm:ss} {Level:w4}] {Message}{NewLine}{Exception}";

    /// <summary>
    ///     Enable or disable debug logging, defaults to enabled
    /// </summary>
    public bool EnableDebugLogging { get; set; } = true;

    /// <summary>
    ///     The default debug message template
    /// </summary>
    public string TraceMessageTemplate { get; set; } =
        "[{Timestamp:HH:mm:ss} {Level:w4}] {Message}{NewLine}{Exception}";

    /// <summary>
    ///     Enable or disable debug logging, defaults to enabled
    /// </summary>
    public bool EnableTraceLogging { get; set; } = true;

    /// <summary>
    ///     Whether the events have the baggage of the current activity, as their properties. The default is <see langword="false" />: baggage comes
    ///     with a request, from whoever sent it, and can hold what doesn't belong in a log.
    /// </summary>
    public bool IncludeActivityBaggage { get; set; }
}
