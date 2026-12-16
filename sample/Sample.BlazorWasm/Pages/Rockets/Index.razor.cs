using Microsoft.AspNetCore.Components;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Sample.BlazorWasm.Pages.Rockets;

public partial class Index : ComponentBase
{
    /// <summary>The number of the page to show, from the query string (<c>?page=2</c>); the first page when it is not given.</summary>
    [SupplyParameterFromQuery] public int? Page { get; set; }

    public OffsetPageOfRocketModel? Rockets { get; private set; }

    public ProblemDetails? Problem { get; private set; }

    /// <summary>How many pages there are; one, when there are no rockets.</summary>
    public int PageCount => Rockets is { } page ? OffsetPages.Count(page.TotalCount, page.PageSize) : 1;

    [Inject] private IRocketsClient Client { get; set; } = null!;

    // the query string changes as the user moves between pages, so the page is loaded whenever the parameters are set
    protected override async Task OnParametersSetAsync()
    {
        try
        {
            Rockets = await Client.ListRockets(null, Page, null);
            Problem = null;
        }
        catch (Exception exception) when (exception.IsFailedCall())
        {
            Problem = exception.ToProblem();
        }
    }
}
