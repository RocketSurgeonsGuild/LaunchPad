using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Pages.Rockets;

public partial class Delete : ComponentBase
{
    /// <summary>The rocket.</summary>
    [Parameter]
    public RocketId Id { get; set; }

    public RocketModel? Model { get; set; }

    public Problem? Problem { get; private set; }

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [Inject] private IMediator Mediator { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        if (( await Mediator.Send(new GetRocket.Request(Id)) ).Value.TryGetValue<RocketModel>(out var model, out var problem)) Model = model;
        else Problem = problem;
    }

    public async Task Save()
    {
        // the version of the rocket the page shows: a rocket changed since is not deleted
        if (!( await Mediator.Send(new DeleteRocket.Request(Id) { IfMatch = Model?.Version }) ).Value.TryGetValue<NoContent>(out _, out var problem))
        {
            Problem = problem;
            return;
        }

        NavigationManager.NavigateTo("/rockets");
    }
}
