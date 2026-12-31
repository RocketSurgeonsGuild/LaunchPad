using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Optionary;

namespace Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks;

/// <summary>
///     Where LaunchPad maps the health check endpoints (<c>MapLaunchPadHealthChecks</c>), and on which port.
/// </summary>
/// <remarks>
///     Optionary binds these options from the <see cref="SectionName" /> configuration section without reflection, for example
///     <c>LaunchPad__HealthChecks__Port=8081</c>, and describes them in the application's <c>appsettings.schema.json</c>. The
///     <see cref="Joints.HealthChecksJoint" /> registers them, and LaunchPad's validation validates them when the host starts. Code can change them with
///     <c>services.Configure&lt;LaunchPadHealthCheckOptions&gt;</c>.
/// </remarks>
[PublicAPI]
[Optionary(SectionName, ValidateOnStart = true)]
[Validation.Rules.Validate]
public sealed class LaunchPadHealthCheckOptions
{
    /// <summary>The configuration section the options are bound from.</summary>
    public const string SectionName = "LaunchPad:HealthChecks";

    // One segment of a path: no route parameter, query or escape, and not one that browsers take out of a path (. and ..).
    private const string Segment = @"(?!\.{1,2}(/|$))[^/\s?#%{}*\\]+";

    /// <summary>
    ///     The port the health check endpoints are served on, alone. When it is <see langword="null" /> (the default) they are served on the
    ///     application's own addresses.
    /// </summary>
    /// <remarks>
    ///     When a port is set, Kestrel also listens on <c>http://*:{Port}</c>, next to the application's own addresses. A request on that port
    ///     for anything but the health check endpoints gets a 404, and so does a request for the health check endpoints on any other port. When
    ///     the server doesn't listen on the port after all (a <c>Listen</c> in code, IIS, HTTP.sys or the in-memory test server), the health
    ///     check endpoints answer on the application's own addresses, as they do with no port.
    /// </remarks>
    // Range is the rule LaunchPad's validation checks, and gives the configuration schema its minimum and maximum.
    [Range(1, 65535)]
    public int? Port { get; set; }

    /// <summary>The path of the health report, which the liveness and readiness paths sit under. The default is <c>/health</c>.</summary>
    /// <remarks>It starts with a slash and doesn't end with one, and is matched as it is: it has no route parameters.</remarks>
    [Validation.Rules.NotEmpty(Message = SectionName + ":Path must be a path that starts with a slash and does not end with one, such as /health")]
    [Validation.Rules.Matches("^(/" + Segment + ")+$", Message = SectionName + ":Path must be a path that starts with a slash and does not end with one, such as /health")]
    public string Path { get; set; } = "/health";

    /// <summary>The liveness path, under <see cref="Path" />. The default is <c>live</c>.</summary>
    [Validation.Rules.NotEmpty(Message = SectionName + ":LivePath must be a path below the health report's, such as live")]
    [Validation.Rules.Matches("^/?" + Segment + "(/" + Segment + ")*$", Message = SectionName + ":LivePath must be a path below the health report's, such as live")]
    public string LivePath { get; set; } = "live";

    /// <summary>The readiness path, under <see cref="Path" />. The default is <c>ready</c>.</summary>
    [Validation.Rules.NotEmpty(Message = SectionName + ":ReadyPath must be a path below the health report's, such as ready")]
    [Validation.Rules.Matches("^/?" + Segment + "(/" + Segment + ")*$", Message = SectionName + ":ReadyPath must be a path below the health report's, such as ready")]
    public string ReadyPath { get; set; } = "ready";

    /// <summary>
    ///     Whether the health report has the exception of each failed check: its type, message, stack trace and inner exceptions. When it is
    ///     <see langword="null" /> (the default) it has them in Development, and where the request came in on <see cref="Port" />.
    /// </summary>
    /// <remarks>
    ///     An exception can name servers, users and queries. Without it the report leaves out a description that is only the exception's
    ///     message too, as that of a check that threw is.
    /// </remarks>
    public bool? IncludeExceptions { get; set; }

    /// <summary>
    ///     The status code each endpoint answers for each <see cref="HealthStatus" />. The defaults are 200 for <see cref="HealthStatus.Healthy" />
    ///     and <see cref="HealthStatus.Degraded" />, and 503 for <see cref="HealthStatus.Unhealthy" />.
    /// </summary>
    public IDictionary<HealthStatus, int> ResultStatusCodes { get; } = new Dictionary<HealthStatus, int>
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
    };
}
