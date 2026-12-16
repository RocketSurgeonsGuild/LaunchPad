using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.BlazorServer.Shared;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Pages.Rockets;

public partial class View : ComponentBase
{
    /// <summary>The rocket, as its route value (<see cref="RouteIds" />).</summary>
    [Parameter]
    public Guid Id { get; set; }

    public RocketModel? Model { get; set; }

    /// <summary>The launches of the rocket, each with a link to its edit form.</summary>
    public IReadOnlyList<LaunchRecordModel> LaunchRecords { get; set; } = [];

    public Problem? Problem { get; private set; }
    [Inject] private IMediator Mediator { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        if (( await Mediator.Send(new GetRocket.Request(Id.ToRocketId())) ).Value.TryGetValue<RocketModel>(out var model, out var problem))
        {
            Model = model;
            LaunchRecords = await Mediator.Stream(new GetRocketLaunchRecords.Request { Id = Id.ToRocketId(), }).ToListAsync();
        }
        else
        {
            Problem = problem;
        }
    }
}
