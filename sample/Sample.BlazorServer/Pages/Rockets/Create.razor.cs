using Keryx;
using Microsoft.AspNetCore.Components;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Operations;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Pages.Rockets;

public partial class Create : ComponentBase
{
    /// <summary>
    ///     The form, with one idempotency key for as long as it is shown: a form submitted twice creates one rocket, and the second submit is
    ///     answered as the first was.
    /// </summary>
    public CreateRocket.RequestViewModel Model { get; set; } = new() { IdempotencyKey = new(Guid.NewGuid().ToString()) };

    public IProblemDetailsData? Problem { get; private set; }

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;

    [Inject] private IMediator Mediator { get; set; } = null!;

    public async Task Save()
    {
        if (!( await Mediator.Send(Model.ToImmutable()) ).TryGetValue<CreateRocket.Response>(out _, out var problem))
        {
            Problem = problem;
            return;
        }

        NavigationManager.NavigateTo("/rockets");
    }
}
