using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     The caller the check used, for the rest of the pipeline of one request with a response or without one. It belongs to the call and not to
///     the service scope, where requests that run at the same time would share it.
/// </summary>
internal sealed class HandedOnCaller
{
    private static readonly AsyncLocal<HandedOnCaller?> Flowing = new();

    private HandedOnCaller(ClaimsPrincipal? caller) => (Caller, IsUnknown) = (CallerClaims.IsSignedIn(caller) ? caller : null, caller is null);

    /// <summary>
    ///     What the check handed on. It is null where no check ran, but not only a check of this pipeline counts: the handler of a stream, for
    ///     which nothing is handed on, sees what the code that reads the stream has.
    /// </summary>
    public static HandedOnCaller? Current => Flowing.Value;

    /// <summary>
    ///     The caller, or null when nobody is signed in.
    /// </summary>
    public ClaimsPrincipal? Caller { get; }

    /// <summary>
    ///     Whether nothing said who the caller is. It may be somebody who is signed in, as in a service scope that a user's request opened.
    /// </summary>
    public bool IsUnknown { get; }

    /// <summary>
    ///     Fails where the execution context doesn't flow. The rest of the pipeline could then get the caller of whatever code resumes it.
    /// </summary>
    public static void RequireFlow()
    {
        if (ExecutionContext.IsFlowSuppressed()) throw new InvalidOperationException("A request can't be sent while ExecutionContext.SuppressFlow() is in effect: its caller would get lost, or be another request's.");
    }

    /// <summary>
    ///     Hands on what the scope answered. Call it in an async method: what called that method keeps its own.
    /// </summary>
    public static void Set(ClaimsPrincipal? caller) => Flowing.Value = new(caller);
}
