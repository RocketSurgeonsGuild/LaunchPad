using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     What a client is told about a refusal: neither the rule nor the reason.
/// </summary>
internal static class Refusals
{
    public const string NotSignedIn = "Sign in to send this request.";
    public const string NotAllowed = "You may not send this request.";

    public static ProblemDetailsException Exception(AccessAnswer answer) =>
        answer == AccessAnswer.NotSignedIn ? new NotAuthenticatedException(NotSignedIn) : new NotAuthorizedException(NotAllowed);
}
