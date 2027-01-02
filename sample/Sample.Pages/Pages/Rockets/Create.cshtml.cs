using Keryx;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.Pages.Pages.Rockets;

public class RocketCreateModel : PageModel
{
    private IMediator Mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();

    // The form binds to the view model: MVC makes no readonly struct, which the request is.
    [BindProperty]
    public CreateRocket.RequestViewModel Model { get; set; } = new();

    // One idempotency key for each form: a form submitted twice creates one rocket, and the second submit is answered as the first was.
    [UsedImplicitly]
    public void OnGet() => Model = new() { IdempotencyKey = new(Guid.NewGuid().ToString()) };

    [UsedImplicitly]
    public async Task<IActionResult> OnPost()
    {
        if (!ModelState.IsValid) return Page();

        if (!( await Mediator.Send(Model.ToImmutable(), HttpContext.RequestAborted) ).TryGetValue<CreateRocket.Response>(out _, out var problem))
        {
            if (this.Refusal(problem) is { } refusal) return refusal;
            ModelState.AddProblem(problem, nameof(Model));
            // The answer is kept with its key, so the corrected form is a new request. The page would show the posted key without the removal.
            ModelState.Remove($"{nameof(Model)}.{nameof(Model.IdempotencyKey)}");
            Model.IdempotencyKey = new(Guid.NewGuid().ToString());
            return Page();
        }

        return RedirectToPage("Index");
    }
}
