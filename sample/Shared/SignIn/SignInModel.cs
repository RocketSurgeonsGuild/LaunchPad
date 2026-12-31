using System.Globalization;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Sample.Core;

namespace Sample.SignIn;

/// <summary>
///     Stands in for an identity provider: whoever gives a name is signed in, without a password. It is there in Development only.
/// </summary>
public sealed class SignInModel(IHostEnvironment environment, TimeProvider? time = null) : PageModel
{
    /// <summary>The address of the page.</summary>
    public const string Address = "/sign-in";

    /// <summary>The claim that says when the user signed in, in seconds since 1970, as in the tokens of OpenID Connect.</summary>
    public const string SignedInAt = "auth_time";

    /// <summary>How long a sign-in lasts.</summary>
    public static readonly TimeSpan Lasts = TimeSpan.FromHours(8);

    /// <summary>Whether the sign-in of <paramref name="user" /> still lasts at <paramref name="now" />.</summary>
    public static bool StillLasts(ClaimsPrincipal user, DateTimeOffset now) =>
        long.TryParse(user.FindFirst(SignedInAt)?.Value, CultureInfo.InvariantCulture, out var signedInAt)
     && now < DateTimeOffset.FromUnixTimeSeconds(signedInAt) + Lasts;

    /// <summary>The name to sign in with, which is the user's ID too.</summary>
    [BindProperty]
    public string? Name { get; set; }

    /// <summary>Whether the user may change what they see.</summary>
    [BindProperty]
    public bool MayChange { get; set; } = true;

    /// <summary>The page that sent the visitor here.</summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Shows the form, or who is signed in.</summary>
    public IActionResult OnGet() => environment.IsDevelopment() ? Page() : NotFound();

    /// <summary>Signs the user in.</summary>
    public IActionResult OnPost()
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (string.IsNullOrWhiteSpace(Name)) return Page();

        var name = Name.Trim();
        // The access rules read the scopes from the claims of the cookie. One made from an identity provider's answer has none unless the
        // application puts them there.
        string[] scopes = MayChange ? [.. Scopes.All] : [Scopes.ReadRockets, Scopes.ReadLaunchRecords];
        var user = new ClaimsIdentity(
            [
                new(ClaimTypes.NameIdentifier, name.ToLowerInvariant()),
                new(ClaimTypes.Name, name),
                new("scope", string.Join(' ', scopes)),
                new(SignedInAt, ( time ?? TimeProvider.System ).GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme
        );
        return SignIn(new(user), new AuthenticationProperties { RedirectUri = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/" }, CookieAuthenticationDefaults.AuthenticationScheme);
    }

    /// <summary>Signs the user out.</summary>
    public IActionResult OnPostSignOut() => SignOut(new AuthenticationProperties { RedirectUri = Address }, CookieAuthenticationDefaults.AuthenticationScheme);
}
