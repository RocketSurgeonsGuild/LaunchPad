using Microsoft.AspNetCore.Components;

using Sample.BlazorWasm.Forms;

namespace Sample.BlazorWasm.Pages.LaunchRecords;

/// <summary>
///     Edits the launch <see cref="Id" /> of the rocket <see cref="RocketId" />, through Sample.Minimal. The launch is read as one of the
///     rocket's (<see cref="IRocketsClient.GetRocketLaunchRecord" />), so an address that pairs a launch with another rocket finds nothing and
///     offers no form, and can't move the launch to that rocket.
/// </summary>
public partial class Edit : ComponentBase
{
    /// <summary>The rocket of the launch.</summary>
    [Parameter]
    public Guid RocketId { get; set; }

    /// <summary>The launch record to edit.</summary>
    [Parameter]
    public Guid Id { get; set; }

    public LaunchRecordForm Model { get; set; } = new();

    public ProblemDetails? Problem { get; private set; }

    /// <summary>Whether the rocket has the launch: the form is offered only then.</summary>
    public bool Found { get; private set; }

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [Inject] private IRocketsClient Client { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            Model = LaunchRecordForm.From(LaunchRecordRequest.From(await Client.GetRocketLaunchRecord(RocketId, Id, RequestHeaders.None)));
            Found = true;
        }
        catch (Exception exception) when (exception.IsFailedCall())
        {
            Problem = exception.ToProblem();
        }
    }

    public async Task Save()
    {
        try
        {
            var request = Model.ToImmutable();
            await Client.EditLaunchRecord(Id, request.ToEditRequest(Id, RocketId), RequestHeaders.IfMatch(request.Version));
        }
        catch (Exception exception) when (exception.IsFailedCall())
        {
            Problem = exception.ToProblem();
            return;
        }

        NavigationManager.NavigateTo($"rockets/{RocketId}");
    }
}
