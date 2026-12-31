namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     What the server fills in a request once a call was read, whatever the call carried: an <c>[ApiService]</c> member is the application's
///     service, and an <c>[ApiIgnore]</c> member what it is on a request that is made without it (<see cref="RequestEmit" />).
/// </summary>
/// <param name="Type">The type that is filled: the request, or its input.</param>
/// <param name="SupportsWith">Whether a <c>with</c> expression changes it; its members are assigned otherwise.</param>
/// <param name="Members">The members the server fills.</param>
/// <param name="Arguments">The arguments that make the type.</param>
/// <param name="Required">The <c>required</c> members of the type.</param>
/// <param name="Experimental">The IDs of the diagnostics the compiler has for its experimental members, which the server names on purpose.</param>
internal sealed record RequestFilling(
    string Type,
    bool SupportsWith,
    EquatableArray<FilledMember> Members,
    EquatableArray<RequestArgument> Arguments,
    EquatableArray<RequiredMember> Required,
    EquatableArray<string> Experimental
);

/// <summary>A member the server fills.</summary>
/// <param name="Name">The member's name.</param>
/// <param name="Service">The type of the service it is, or null for one that has its default.</param>
/// <param name="IsNullable">Whether it can be null, so the application may have no such service.</param>
internal sealed record FilledMember(string Name, string? Service, bool IsNullable);

/// <summary>An argument of the constructor that makes a request.</summary>
/// <param name="Member">The member whose value it is, or null for one that is the parameter's default.</param>
/// <param name="Default">The default of the parameter (<see cref="ParameterDefault" />).</param>
/// <param name="IsService">Whether the value is the service the server fills the member with, and not the caller's.</param>
/// <param name="Type">The type of the parameter where the member has another, which could fit the parameter of another constructor as well.</param>
internal sealed record RequestArgument(string? Member, string Default, bool IsService, string? Type);

/// <summary>A <c>required</c> member of a request.</summary>
/// <param name="Name">Its name.</param>
/// <param name="IsRead">Whether its value can be read.</param>
/// <param name="IsService">Whether it is the service the server fills the member with, and not the caller's.</param>
internal sealed record RequiredMember(string Name, bool IsRead, bool IsService);
