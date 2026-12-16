using Microsoft.AspNetCore.Mvc;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.Pages.Pages.Rockets;

public class RocketDeleteModel : RocketViewModel
{
    /// <summary>The version of the rocket the page showed: the delete answers 412 when the rocket was changed since.</summary>
    [BindProperty]
    public Guid? Version { get; set; }

    public async Task<IActionResult> OnPost() =>
        ( await Mediator.Send(new DeleteRocket.Request(Id) { IfMatch = Version }, HttpContext.RequestAborted) ).Value.TryGetValue<NoContent>(out _, out var problem)
            ? RedirectToPage("Index")
            : ProblemResult(problem);
}
