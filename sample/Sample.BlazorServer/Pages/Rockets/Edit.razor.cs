using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.BlazorServer.Shared;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Pages.Rockets;

public partial class Edit : ComponentBase
{
    /// <summary>The rocket, as its route value (<see cref="RouteIds" />).</summary>
    [Parameter]
    public Guid Id { get; set; }

    public EditRocket.RequestViewModel Model { get; set; } = new();

    public Problem? Problem { get; private set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    private IMediator Mediator { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        if (( await Mediator.Send(new GetRocket.Request(Id.ToRocketId())) ).Value.TryGetValue<RocketModel>(out var rocket, out var problem))
        {
            Model = EditRocket.MapRequest(rocket);
        }
        else
        {
            Problem = problem;
        }
    }

    public async Task Save()
    {
        if (!( await Mediator.Send(Model.ToImmutable() with { Id = Id.ToRocketId(), }) ).Value.TryGetValue<RocketModel>(out _, out var problem))
        {
            Problem = problem;
            return;
        }

        NavigationManager.NavigateTo("/rockets");
    }
}
