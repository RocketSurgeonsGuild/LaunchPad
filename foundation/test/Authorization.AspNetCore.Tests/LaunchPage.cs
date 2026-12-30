using Keryx;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace Authorization.AspNetCore.Tests;

/// <summary>The document around the page, which the server renders once.</summary>
[Route("/launches")]
public sealed class LaunchDocument : ComponentBase
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<LaunchPage>(0);
        builder.AddComponentRenderMode(new InteractiveServerRenderMode(prerender: false));
        builder.CloseComponent();
    }
}

/// <summary>
///     A page with one button, which announces news to every open page. Each page sends a request when it hears of it, in the call of whoever
///     clicked.
/// </summary>
public sealed class LaunchPage : ComponentBase, IDisposable
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private LaunchPadNews News { get; set; } = null!;
    [Inject] private Seen Seen { get; set; } = null!;
    [Inject] private KeptSenders Kept { get; set; } = null!;
    [Inject] private IServiceProvider Services { get; set; } = null!;
    [CascadingParameter] private Task<AuthenticationState> Session { get; set; } = null!;

    private string _user = "nobody";

    protected override async Task OnInitializedAsync()
    {
        _user = ( await Session ).User.Identity?.Name ?? "nobody";
        Kept.Keep(_user, Services);
        News.Announced += Hear;
        Seen.Answer($"{_user} opened", ( await Sender.Send(new WhoAmI.Request()) ).Text());
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, News.Announce));
        builder.CloseElement();
    }

    private async Task Hear()
    {
        // At once, and as a page should, on its own dispatcher. Both have the context of whoever clicked.
        Seen.Answer($"{_user} heard", ( await Sender.Send(new WhoAmI.Request()) ).Text());
        await InvokeAsync(async () => Seen.Answer($"{_user} rendered", ( await Sender.Send(new WhoAmI.Request()) ).Text()));
    }

    public void Dispose() => News.Announced -= Hear;
}
