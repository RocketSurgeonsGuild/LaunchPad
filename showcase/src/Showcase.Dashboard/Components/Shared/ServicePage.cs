using Microsoft.AspNetCore.Components;

using Showcase.Dashboard.Services;

namespace Showcase.Dashboard.Components.Shared;

/// <summary>
///     A page that shows what a service knows: it loads when it opens and again every few seconds, as the factory builds and the rockets fly
///     whether anybody clicks or not, and it shows why a service said no in place of failing.
/// </summary>
public abstract class ServicePage : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _closing = new();

    /// <summary>Why the last call failed, for <see cref="Notice" />.</summary>
    protected string? Error { get; private set; }

    /// <summary>What the last action did, for <see cref="Notice" />.</summary>
    protected string? Done { get; private set; }

    /// <summary>Whether the first load has answered, whatever it answered.</summary>
    protected bool Loaded { get; private set; }

    /// <summary>Cancelled when the page closes.</summary>
    protected CancellationToken Closing => _closing.Token;

    /// <summary>How often the page loads again.</summary>
    protected virtual TimeSpan RefreshEvery => TimeSpan.FromSeconds(5);

    /// <summary>Asks the services for what the page shows.</summary>
    protected abstract Task LoadAsync();

    protected override async Task OnInitializedAsync()
    {
        await ReloadAsync();
        Loaded = true;
        _ = RefreshAsync();
    }

    /// <summary>Does what the user asked, says <paramref name="done" /> when the service did it, and loads the page again.</summary>
    protected async Task ActAsync(Func<Task> action, string done)
    {
        Done = null;
        if (await TryAsync(action))
        {
            await ReloadAsync();
            if (Error is null) Done = done;
        }
    }

    /// <summary>Says why something the page did by itself didn't work.</summary>
    protected void Fail(string error)
    {
        Done = null;
        Error = error;
    }

    private Task ReloadAsync() => TryAsync(LoadAsync);

    private async Task<bool> TryAsync(Func<Task> action)
    {
        try
        {
            await action();
            Error = null;
            return true;
        }
        catch (Exception exception) when (exception.IsFailedCall() && !_closing.IsCancellationRequested)
        {
            Done = null;
            Error = exception.ToMessage();
            return false;
        }
    }

    private async Task RefreshAsync()
    {
        using var timer = new PeriodicTimer(RefreshEvery);
        try
        {
            while (await timer.WaitForNextTickAsync(_closing.Token))
            {
                await InvokeAsync(
                    async () =>
                    {
                        await ReloadAsync();
                        StateHasChanged();
                    }
                );
            }
        }
        catch (OperationCanceledException)
        {
            // the page closed
        }
    }

    public void Dispose()
    {
        _closing.Cancel();
        _closing.Dispose();
        GC.SuppressFinalize(this);
    }
}
