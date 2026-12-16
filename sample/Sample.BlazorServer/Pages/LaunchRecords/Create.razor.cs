using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.LaunchRecords;

namespace Sample.BlazorServer.Pages.LaunchRecords;

/// <summary>
///     Schedules a launch of the rocket <see cref="RocketId" />: the form binds to <see cref="CreateLaunchRecord.RequestViewModel" />, is
///     validated with the rules of <see cref="CreateLaunchRecord.Request" />, and sends the request the view model makes.
/// </summary>
public partial class Create : ComponentBase
{
    /// <summary>The rocket to launch. A route value is a <see cref="Guid" />: the router can't make a <see cref="Core.Models.RocketId" />.</summary>
    [Parameter]
    public Guid RocketId { get; set; }

    public CreateLaunchRecord.RequestViewModel Model { get; set; } = new();

    public Problem? Problem { get; private set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    private IMediator Mediator { get; set; } = null!;

    protected override void OnParametersSet() => Model.RocketId = (RocketId)RocketId;

    public async Task Save()
    {
        if (!( await Mediator.Send(Model.ToImmutable()) ).Value.TryGetValue<CreateLaunchRecord.Response>(out _, out var problem))
        {
            Problem = problem;
            return;
        }

        NavigationManager.NavigateTo($"/rockets/{RocketId}");
    }
}
