using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Makes the response that refuses a request: its <see cref="Unauthorized" /> or its <see cref="Forbidden" /> case. Without one registered
///     for a response, a refusal throws <see cref="NotAuthenticatedException" /> or <see cref="NotAuthorizedException" />.
/// </summary>
/// <typeparam name="TResponse">The response. Keryx passes over the check for a response that doesn't fit a constraint, so there is none.</typeparam>
[PublicAPI]
public interface IAuthorizationRefusal<out TResponse>
{
    /// <summary>
    ///     Makes the response for a caller who isn't signed in.
    /// </summary>
    /// <param name="problem">The case.</param>
    /// <returns>The response.</returns>
    TResponse Create(Unauthorized problem);

    /// <summary>
    ///     Makes the response for a caller who may not send the request.
    /// </summary>
    /// <param name="problem">The case.</param>
    /// <returns>The response.</returns>
    TResponse Create(Forbidden problem);
}
