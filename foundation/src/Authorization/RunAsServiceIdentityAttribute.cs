namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and
///     whatever it sends that not everyone may send is refused.
/// </summary>
/// <remarks>
///     <para>
///         It goes on the type derived from <c>Received&lt;TEvent&gt;</c>. The service scope of the delivery gets the identity when the check lets the
///         event run, and it ends with that scope. A scope the handler opens itself doesn't have it.
///     </para>
///     <para>It says nothing about who may send the event: that is up to the broker.</para>
/// </remarks>
/// <example>
///     <code>
///     [RunAsServiceIdentity("payments", "orders:write")]
///     public sealed record Message(PaymentSettled Event) : Received&lt;PaymentSettled&gt;(Event);
///     </code>
/// </example>
/// <param name="name">The name of the service, which the log shows as <c>service:{name}</c>.</param>
/// <param name="scopes">The scopes it has. Without any it may send what asks for a signed-in caller only.</param>
/// <exception cref="ArgumentException">The name is blank, or a scope is blank or has white space in it.</exception>
[PublicAPI]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RunAsServiceIdentityAttribute(string name, params string[] scopes) : Attribute
{
    /// <summary>
    ///     The name of the service.
    /// </summary>
    public string Name => Identity.Name;

    /// <summary>
    ///     The scopes it has.
    /// </summary>
    public IReadOnlyList<string> Scopes => Identity.Scopes;

    internal ServiceIdentity Identity { get; } = new(name, scopes);
}
