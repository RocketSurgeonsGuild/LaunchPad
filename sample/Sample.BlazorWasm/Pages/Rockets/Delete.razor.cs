using Microsoft.AspNetCore.Components;

namespace Sample.BlazorWasm.Pages.Rockets;

public partial class Delete : ComponentBase
{
    [Parameter] public Guid Id { get; set; }

    public RocketModel? Model { get; set; }

    public ProblemDetails? Problem { get; private set; }

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [Inject] private IRocketsClient Client { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            Model = await Client.GetRocket(Id, RequestHeaders.None);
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
            // the version of the rocket the page shows: a rocket changed since is not deleted
            await Client.DeleteRocket(Id, RequestHeaders.IfMatch(Model?.Version));
        }
        catch (Exception exception) when (exception.IsFailedCall())
        {
            Problem = exception.ToProblem();
            return;
        }

        NavigationManager.NavigateTo("rockets");
    }
}
