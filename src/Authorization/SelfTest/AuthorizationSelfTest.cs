using Keryx;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Sends the <see cref="AuthorizationProbes" /> when the host starts, before the hosted services registered after it start, and stops the application
///     when one of them isn't answered by the check. An application without a mediator is left alone.
/// </summary>
internal sealed class AuthorizationSelfTest(IServiceScopeFactory scopes) : IHostedLifecycleService
{
    /// <summary>
    ///     Answers a request of the self test, and leaves every other one alone.
    /// </summary>
    public static bool Answers<TRequest>(TRequest request)
    {
        if (request is not IAuthorizationProbe probe) return false;
        probe.Result?.Checked();
        return true;
    }

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            if (scope.ServiceProvider.GetService<ISender>() is not { } sender) return;

            await RequireAsync("a request with a response", async result => await sender.Send(new AuthorizationProbes.WithResponse.Request(result), cancellationToken).ConfigureAwait(false) is null)
               .ConfigureAwait(false);
            await RequireAsync(
                    "a request with no response",
                    async result =>
                    {
                        await sender.Send(new AuthorizationProbes.WithoutResponse.Request(result), cancellationToken).ConfigureAwait(false);
                        return true;
                    }
                )
               .ConfigureAwait(false);
            await RequireAsync(
                    "a stream",
                    async result =>
                    {
                        await foreach (var _ in sender.Stream(new AuthorizationProbes.Streamed.Request(result), cancellationToken).ConfigureAwait(false)) return false;
                        return true;
                    }
                )
               .ConfigureAwait(false);
        }

        async Task RequireAsync(string kind, Func<ProbeResult, Task<bool>> send)
        {
            var result = new ProbeResult();
            bool answered;
            try
            {
                answered = await send(result).ConfigureAwait(false);
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                throw new InvalidOperationException(Message(kind, "the mediator could not send it, for the reason in the inner exception"), e);
            }

            if (!answered || !result.OnlyChecked) throw new InvalidOperationException(Message(kind, "something else answered it"));
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static string Message(string kind, string what) =>
        $"The application doesn't start, since its requests could run without their access rules being checked. {nameof(AuthorizationCheck)} of Rocket.Surgery.LaunchPad.Authorization didn't answer the self test for {kind}: {what}. "
      + $"The check is missing from the mediator's pipelines where an [assembly: ExcludeBehavior(typeof({nameof(AuthorizationCheck)}))] takes it out, or where the project that calls AddKeryx() was built without the package.";
}
