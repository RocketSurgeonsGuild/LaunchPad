using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Says who the caller of its service scope is. LaunchPad asks it for every request that is sent in the scope, open ones too, and remembers
///     nothing, so a caller that changes within the scope is seen.
/// </summary>
/// <remarks>
///     <para>
///         Register it as a scoped service. It answers for its own scope only and never from what happens to run around the request: an
///         <c>HttpContext</c>, or anything else that flows with the call, can be somebody else's.
///     </para>
///     <para>
///         A caller ends with its scope, so a provider answers nobody once its scope is disposed. The mediator doesn't ask after that either, but
///         other code that holds the provider could.
///     </para>
///     <para>
///         An application on a host LaunchPad doesn't know registers its own. Without one the only callers are those a
///         scope was given, such as a <see cref="ServiceIdentity" />, and any other request with an access rule is refused.
///     </para>
///     <para>
///         The mediator asks a scope that was given a caller for that one first. A provider of the application's own isn't told, so a service that
///         asks the provider doesn't see a service identity.
///     </para>
/// </remarks>
[PublicAPI]
public interface ICallerProvider
{
    /// <summary>
    ///     Who the caller is now.
    /// </summary>
    /// <param name="cancellationToken">Cancels the question.</param>
    /// <returns>
    ///     The caller. For somebody who isn't signed in answer a principal without an authenticated identity, and null where you can't tell who it is.
    ///     Both are refused by every access rule. A request that anyone may send runs, but not with an idempotency key where you can't tell: the key
    ///     could be another caller's.
    /// </returns>
    ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken);
}
