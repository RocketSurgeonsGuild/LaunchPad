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
    /// <summary>The rocket to launch.</summary>
    [Parameter]
    public RocketId RocketId { get; set; }

    /// <summary>
    ///     The form, with one idempotency key for as long as it is shown: a form submitted twice schedules one launch, and the second submit is
    ///     answered as the first was.
    /// </summary>
    public CreateLaunchRecord.RequestViewModel Model { get; set; } = new() { IdempotencyKey = new(Guid.NewGuid().ToString()) };

    public IProblemDetailsData? Problem { get; private set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    private IMediator Mediator { get; set; } = null!;

    protected override void OnParametersSet() => Model.RocketId = RocketId;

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
