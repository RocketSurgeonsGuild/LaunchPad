using Keryx;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;
// PageModel has NotFound() and Conflict() methods, and Rocket is a property here, so the problem cases need aliases
using ConflictProblem = Rocket.Surgery.LaunchPad.Foundation.Conflict;
using NotFoundProblem = Rocket.Surgery.LaunchPad.Foundation.NotFound;

namespace Sample.Pages.Pages.Rockets;

public class RocketViewModel : PageModel
{
    private protected IMediator Mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();

    [UsedImplicitly]
    [BindProperty(SupportsGet = true)]
    public RocketId Id { get; set; }

    public RocketModel Rocket { get; set; } = null!;

    public virtual async Task<IActionResult> OnGet()
    {
        if (!( await Mediator.Send(new GetRocket.Request(Id), HttpContext.RequestAborted) ).TryGetValue<RocketModel>(out var rocket, out var problem))
        {
            return ProblemResult(problem);
        }

        Rocket = rocket;
        return Page();
    }

    /// <summary>
    ///     Answers a problem that leaves nothing to show with its HTTP status, and sends a visitor who may not do it to the sign-in page.
    /// </summary>
    private protected IActionResult ProblemResult(IProblemDetailsData problem) => this.Refusal(problem) ?? StatusCode(
        problem switch
        {
            NotFoundProblem => StatusCodes.Status404NotFound,
            ConflictProblem => StatusCodes.Status409Conflict,
            PreconditionFailed => StatusCodes.Status412PreconditionFailed,
            _ => StatusCodes.Status400BadRequest,
        }
    );
}
