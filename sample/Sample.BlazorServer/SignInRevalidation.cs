using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

using Sample.SignIn;

namespace Sample.BlazorServer;

/// <summary>
///     Ends the sign-in of a page that stays open when its time is up. Blazor reads the user once, when the page opens, so without it a tab
///     that is never closed would keep its user for good. It knows of the time only: a tab that is open while the user signs out in another keeps
///     its user until then. An application with accounts looks here whether the account still may, and whether the user signed out.
/// </summary>
internal class SignInRevalidation(ILoggerFactory loggerFactory, TimeProvider? time = null) : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(5);

    protected override Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken) =>
        Task.FromResult(SignInModel.StillLasts(authenticationState.User, ( time ?? TimeProvider.System ).GetUtcNow()));
}
