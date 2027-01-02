using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Pages.Rockets;

public partial class Index : ComponentBase
{
    /// <summary>The number of the page to show, from the query string (<c>?page=2</c>); the first page when it is not given.</summary>
    [SupplyParameterFromQuery] public int? Page { get; set; }

    public OffsetPage<RocketModel>? Rockets { get; private set; }

    public IProblemDetailsData? Problem { get; private set; }

    [Inject] private IMediator Mediator { get; set; } = null!;

    // the query string changes as the user moves between pages, so the page is loaded whenever the parameters are set
    protected override async Task OnParametersSetAsync()
    {
        if (( await Mediator.Send(new ListRockets.Request(null, Page)) ).TryGetValue<OffsetPage<RocketModel>>(out var rockets, out var problem))
        {
            Rockets = rockets;
            Problem = null;
        }
        else
        {
            Problem = problem;
        }
    }
}
