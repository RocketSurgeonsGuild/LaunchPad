namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>What an access rule on a request asks of the caller.</summary>
internal enum AccessRuleKind
{
    /// <summary><c>[RequireSignedIn]</c>: only that somebody is signed in, which every other rule asks too.</summary>
    SignedIn,

    /// <summary><c>[RequireScope]</c>: every one of the names.</summary>
    AllScopes,

    /// <summary><c>[RequireAnyScope]</c>: one of the names.</summary>
    AnyScope,

    /// <summary><c>[RequirePolicy]</c>: the policy of the one name, whose requirements only the running application knows.</summary>
    Policy,

    /// <summary>A rule the generators don't know, of which they can say only that the caller has to be signed in.</summary>
    Other,
}

/// <summary>
///     One access rule of a request (<c>Rocket.Surgery.LaunchPad.Authorization</c>), its own or one of its base classes'. All the rules of a
///     request have to pass.
/// </summary>
/// <param name="Kind">What the rule asks.</param>
/// <param name="Names">The scopes, or the one policy.</param>
/// <param name="IsReadable">
///     False where a name can't be read when the server is generated, such as a constant another source generator writes. The running
///     application asks the rule all the same, but nothing may be published as if <paramref name="Names" /> were all of it.
/// </param>
internal sealed record AccessRuleModel(AccessRuleKind Kind, EquatableArray<string> Names, bool IsReadable);
