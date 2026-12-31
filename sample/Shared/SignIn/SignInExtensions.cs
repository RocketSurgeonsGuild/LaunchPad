using Microsoft.AspNetCore.Authentication.Cookies;

namespace Sample.SignIn;

internal static class SignInExtensions
{
    /// <summary>
    ///     Has whoever opens the application sign in by name, on the page a real one gets from its identity provider. The cookie isn't made longer
    ///     by using it: it keeps the scopes the user had when they signed in.
    /// </summary>
    public static IServiceCollection AddSignIn(this IServiceCollection services)
    {
        services
           .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
           .AddCookie(
                static options =>
                {
                    options.LoginPath = SignInModel.Address;
                    options.AccessDeniedPath = SignInModel.Address;
                    options.ExpireTimeSpan = SignInModel.Lasts;
                    options.SlidingExpiration = false;
                }
            );
        return services;
    }
}
