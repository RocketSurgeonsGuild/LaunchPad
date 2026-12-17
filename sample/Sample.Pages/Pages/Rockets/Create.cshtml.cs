using Keryx;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.Pages.Pages.Rockets;

public class RocketCreateModel : PageModel
{
    private IMediator Mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();

    [BindProperty]
    public CreateRocket.Request Model { get; set; } = new();

    // One idempotency key for each form: a form submitted twice creates one rocket, and the second submit is answered as the first was.
    [UsedImplicitly]
    public void OnGet() => Model = new() { IdempotencyKey = Guid.NewGuid().ToString() };

    [UsedImplicitly]
    public async Task<ActionResult> OnPost()
    {
        if (!ModelState.IsValid) return Page();

        if (!( await Mediator.Send(Model, HttpContext.RequestAborted) ).Value.TryGetValue<CreateRocket.Response>(out _, out var problem))
        {
            ModelState.AddModelError(string.Empty, problem.Message());
            return Page();
        }

        return RedirectToPage("Index");
    }
}
