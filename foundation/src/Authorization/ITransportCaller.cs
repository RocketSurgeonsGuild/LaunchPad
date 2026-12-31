using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Tells LaunchPad's <see cref="ICallerProvider" /> of a service scope whose user a transport knows. It is only what that one answers then: an
///     application's own provider is still the one that is asked, whether it takes that answer or gives another.
/// </summary>
internal interface ITransportCaller
{
    /// <summary>
    ///     Says how to ask for the user of the scope. The first one to say so counts.
    /// </summary>
    void Is(Func<CancellationToken, ValueTask<ClaimsPrincipal?>> user);
}
