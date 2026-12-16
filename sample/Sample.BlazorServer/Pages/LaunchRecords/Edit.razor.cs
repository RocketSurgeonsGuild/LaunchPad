using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Pages.LaunchRecords;

/// <summary>
///     Edits the launch <see cref="Id" /> of the rocket <see cref="RocketId" />: the form binds to
///     <see cref="EditLaunchRecord.RequestViewModel" />, made from the launch record's current values, is validated with the rules of
///     <see cref="EditLaunchRecord.Request" />, and sends the request the view model makes. The launch is loaded through
///     <see cref="GetRocketLaunchRecord" />, so an address that pairs a launch with another rocket finds nothing and offers no form, and
///     can't move the launch to that rocket.
/// </summary>
public partial class Edit : ComponentBase
{
    // Route values are Guids: the router can't make a strong id.

    /// <summary>The rocket of the launch.</summary>
    [Parameter]
    public Guid RocketId { get; set; }

    /// <summary>The launch record to edit.</summary>
    [Parameter]
    public Guid Id { get; set; }

    public EditLaunchRecord.RequestViewModel Model { get; set; } = new();

    public Problem? Problem { get; private set; }

    /// <summary>Whether the rocket has the launch: the form is offered only then.</summary>
    public bool Found { get; private set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    private IMediator Mediator { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        var request = new GetRocketLaunchRecord.Request { Id = (RocketId)RocketId, LaunchRecordId = (LaunchRecordId)Id, };
        if (( await Mediator.Send(request) ).Value.TryGetValue<LaunchRecordModel>(out var launchRecord, out var problem))
        {
            Model = EditLaunchRecord.MapRequest(launchRecord) with { RocketId = (RocketId)RocketId, };
            Found = true;
        }
        else
        {
            Problem = problem;
        }
    }

    public async Task Save()
    {
        if (!( await Mediator.Send(Model.ToImmutable() with { Id = (LaunchRecordId)Id, RocketId = (RocketId)RocketId, }) ).Value.TryGetValue<LaunchRecordModel>(out _, out var problem))
        {
            Problem = problem;
            return;
        }

        NavigationManager.NavigateTo($"/rockets/{RocketId}");
    }
}
