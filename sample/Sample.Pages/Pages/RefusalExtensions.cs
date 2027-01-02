using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Sample.Pages.Pages;

internal static class RefusalExtensions
{
    /// <summary>
    ///     Sends a visitor whose request was refused to the sign-in page, or answers <see langword="null" /> where <paramref name="problem" /> is
    ///     another one. ASP.NET Core reads no authorization attribute on a page's handler, so each page asks when the mediator answers.
    /// </summary>
    public static IActionResult? Refusal(this PageModel page, IProblemDetailsData problem) =>
        problem switch
        {
            Unauthorized => page.Challenge(),
            Forbidden => page.Forbid(),
            _ => null,
        };
}
