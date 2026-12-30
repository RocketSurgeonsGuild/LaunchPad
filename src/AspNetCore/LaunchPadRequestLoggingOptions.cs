using Optionary;

namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     What LaunchPad's request logging (<c>UseLaunchPadRequestLogging</c>) adds to the event of each request.
/// </summary>
/// <remarks>
///     Optionary binds these options from the <see cref="SectionName" /> configuration section without reflection, for example
///     <c>LaunchPad__RequestLogging__IncludeQueryString=true</c>, and describes them in the application's <c>appsettings.schema.json</c>. The
///     <see cref="Joints.SerilogRequestLoggingJoint" /> registers them. Code can change them with
///     <c>services.Configure&lt;LaunchPadRequestLoggingOptions&gt;</c>.
/// </remarks>
[PublicAPI]
[Optionary(SectionName, ValidateOnStart = true)]
public sealed class LaunchPadRequestLoggingOptions
{
    /// <summary>The configuration section the options are bound from.</summary>
    public const string SectionName = "LaunchPad:RequestLogging";

    /// <summary>
    ///     Whether the event has the whole query string, as its <c>QueryString</c> property. The default is <see langword="false" />.
    /// </summary>
    /// <remarks>
    ///     A query string can carry what doesn't belong in a log: SignalR's clients, for one, send their access token in it. Turn this on only
    ///     where no client sends such a value.
    /// </remarks>
    public bool IncludeQueryString { get; set; }
}
