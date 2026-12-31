using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;
// PageModel has a NotFound() method, so the problem case needs an alias
using NotFoundProblem = Rocket.Surgery.LaunchPad.Foundation.NotFound;

namespace Sample.Pages.Pages.Rockets;

public class RocketEditModel : RocketViewModel
{
    // The form binds to the view model: MVC makes no readonly struct, which the request is.
    [BindProperty]
    public EditRocket.RequestViewModel Model { get; set; } = new();

    public override async Task<IActionResult> OnGet()
    {
        var result = await base.OnGet();
        if (result is PageResult) Model = EditRocket.MapRequest(Rocket);
        return result;
    }

    public async Task<IActionResult> OnPost()
    {
        if (!ModelState.IsValid) return await base.OnGet();

        if (!( await Mediator.Send(Model.ToImmutable() with { Id = Id, }, HttpContext.RequestAborted) ).Value.TryGetValue<Core.Models.RocketModel>(out _, out var problem))
        {
            if (this.Refusal(problem) is { } refusal) return refusal;
            if (problem is NotFoundProblem) return NotFound();
            ModelState.AddProblem(problem, nameof(Model));
            return await base.OnGet();
        }

        return RedirectToPage("Index");
    }
}
