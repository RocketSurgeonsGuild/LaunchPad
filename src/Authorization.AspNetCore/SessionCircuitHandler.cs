using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Marks the service scope of a Blazor Server session, whose caller is the user of the session.
/// </summary>
/// <remarks>Blazor makes it in the session's scope, and calls it before it renders a component and before the application's own handlers.</remarks>
internal sealed class SessionCircuitHandler(ScopeCallerProvider caller) : CircuitHandler
{
    public override int Order => int.MinValue;

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        caller.IsSession();
        return Task.CompletedTask;
    }
}
