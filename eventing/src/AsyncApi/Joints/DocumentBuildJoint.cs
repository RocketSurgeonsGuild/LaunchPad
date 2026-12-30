using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;
using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

/// <summary>
///     Ends a worker service at the moment its host is built while the build writes its documents (<see cref="DocumentBuild" />), so nothing
///     of it runs then: none of its hosted services, whoever they are of, and nothing its program does after <c>ConfigureDovetail()</c>. Its
///     documents need the services of the host only.
///     Implements the <see cref="IHostCreatedJoint{T}" />
/// </summary>
/// <remarks>
///     <para>
///         The build's tool writes the documents once the application has started, or has ended without an error, and
///         <see cref="HostAbortedException" /> is no error to it: it is how .NET's tools end an application they need the host of only.
///     </para>
///     <para>
///         A web application goes on, as its endpoints are mapped after its host is built, and so does a program that builds another host
///         after the one the tool asks.
///     </para>
/// </remarks>
/// <seealso cref="IHostCreatedJoint{T}" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class DocumentBuildJoint : IHostCreatedJoint<IHost>
{
    /// <summary>Runs before every joint that doesn't say when it runs: those may use what the build doesn't have.</summary>
    public int Priority => int.MinValue;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (DocumentBuild.IsRunning && host is not WebApplication && BuildTimeDocuments.AreAskedOf(host)) throw new HostAbortedException();
    }
}
