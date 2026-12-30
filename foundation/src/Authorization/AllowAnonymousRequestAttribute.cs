namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Anyone may send the request, signed in or not.
/// </summary>
/// <remarks>
///     <para>
///         It isn't inherited: each open request says so itself, or a new request could be open because of a base class nobody looked at. Beside
///         an access rule, on the request or on a base class, it is ignored.
///     </para>
///     <para>It opens the request and no endpoint: a fallback policy, or <c>RequireAuthorization()</c> on a group, still holds.</para>
/// </remarks>
[PublicAPI]
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class AllowAnonymousRequestAttribute : Attribute;
