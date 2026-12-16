using Microsoft.AspNetCore.Components;

using Sample.BlazorWasm.Forms;

namespace Sample.BlazorWasm.Pages.LaunchRecords;

/// <summary>Schedules a launch of the rocket <see cref="RocketId" />, through Sample.Minimal.</summary>
public partial class Create : ComponentBase
{
    /// <summary>The rocket to launch.</summary>
    [Parameter]
    public Guid RocketId { get; set; }

    public LaunchRecordForm Model { get; set; } = new();

    // one key for as long as the form is shown: a form submitted twice schedules one launch
    private readonly string _idempotencyKey = RequestHeaders.NewIdempotencyKey();

    public ProblemDetails? Problem { get; private set; }

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [Inject] private IRocketsClient Client { get; set; } = null!;

    public async Task Save()
    {
        try
        {
            await Client.CreateLaunchRecord(Model.ToImmutable().ToCreateRequest(RocketId), _idempotencyKey);
        }
        catch (Exception exception) when (exception.IsFailedCall())
        {
            Problem = exception.ToProblem();
            return;
        }

        NavigationManager.NavigateTo($"rockets/{RocketId}");
    }
}
