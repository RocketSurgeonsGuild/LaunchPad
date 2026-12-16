using Keryx;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.Pages.Pages.Rockets;

public class RocketIndexModel : PageModel
{
    private IMediator Mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();

    /// <summary>The number of the page to show, from the query string (<c>?pageNumber=2</c>); the first page when it is not given.</summary>
    /// <remarks>Not page: Razor Pages routes by a <c>page</c> route value, the page's own path.</remarks>
    [BindProperty(SupportsGet = true)]
    public int? PageNumber { get; set; }

    [UsedImplicitly] public OffsetPage<RocketModel> Rockets { get; set; } = null!;

    /// <summary>How many pages there are; one, when there are no rockets.</summary>
    public int PageCount => Math.Max(1, (int)Math.Ceiling(Rockets.TotalCount / (double)Rockets.PageSize));

    public async Task<IActionResult> OnGet()
    {
        if (!( await Mediator.Send(new ListRockets.Request(null, PageNumber), HttpContext.RequestAborted) ).Value.TryGetValue<OffsetPage<RocketModel>>(out var rockets, out var problem))
        {
            // the only problem is a page number out of range
            return StatusCode(StatusCodes.Status422UnprocessableEntity, problem.Message());
        }

        Rockets = rockets;
        return Page();
    }
}
