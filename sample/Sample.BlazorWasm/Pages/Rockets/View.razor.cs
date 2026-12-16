using Microsoft.AspNetCore.Components;

namespace Sample.BlazorWasm.Pages.Rockets;

public partial class View : ComponentBase
{
    [Parameter] public Guid Id { get; set; }

    public RocketModel? Model { get; set; }

    /// <summary>The launches of the rocket, each with a link to its edit form.</summary>
    public IReadOnlyList<LaunchRecordModel> LaunchRecords { get; set; } = [];

    public ProblemDetails? Problem { get; private set; }

    [Inject] private IRocketsClient Client { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            Model = await Client.GetRocket(Id, RequestHeaders.None);
            LaunchRecords = await Client.GetRocketLaunchRecords(Id).ToListAsync();
        }
        catch (Exception exception) when (exception.IsFailedCall())
        {
            Problem = exception.ToProblem();
        }
    }
}
