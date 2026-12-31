using System.Collections.Concurrent;
using System.Diagnostics;

using Events.EntityFramework.Tests.Sender;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.EntityFramework.Tests;

/// <summary>
///     An instance of the application that sends the outbox in a process of its own. What it logs is kept, so a test that waits for it in vain
///     says what it did instead.
/// </summary>
internal sealed class SenderProcess : IAsyncDisposable
{
    private readonly Process _process;
    private readonly ConcurrentQueue<string> _output = [];
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private SenderProcess(Process process)
    {
        _process = process;
        _output.Enqueue($"{DateTime.UtcNow:HH:mm:ss.fff} started by the test");
        process.OutputDataReceived += (_, line) => Keep(line.Data);
        process.ErrorDataReceived += (_, line) => Keep(line.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public int Id => _process.Id;

    /// <summary>How often it asked for the lease and didn't get it.</summary>
    public int Refusals => _output.Count(line => line.EndsWith(SenderOutput.Refused, StringComparison.Ordinal));

    /// <summary>Starts an instance on a database whose tables are there. It sends nothing until <see cref="Send" />.</summary>
    /// <param name="database">The kind of the database.</param>
    /// <param name="connectionString">The database.</param>
    /// <param name="lease">How long its lease lasts.</param>
    /// <param name="hangAfter">The send it never comes back from, as if the process had died in it.</param>
    public static SenderProcess Start(DatabaseKind database, string connectionString, TimeSpan lease, int hangAfter = int.MaxValue)
    {
        var dotnet = Environment.ProcessPath is { } path && Path.GetFileNameWithoutExtension(path) == "dotnet" ? path : "dotnet";
        var start = new ProcessStartInfo(dotnet) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { typeof(LaunchContext).Assembly.Location, $"{database}", connectionString, lease.ToString(), $"{hangAfter}" }) start.ArgumentList.Add(argument);
        return new(Process.Start(start)!);
    }

    /// <summary>
    ///     Waits until the process runs and has used its database once. On a busy machine that alone takes longer than anything a test waits for
    ///     afterwards, and it says nothing about the outbox, so it has a limit of its own.
    /// </summary>
    public async Task IsReady(CancellationToken cancellationToken)
    {
        try
        {
            await Task.WhenAny(_ready.Task, _process.WaitForExitAsync(cancellationToken)).WaitAsync(TimeSpan.FromMinutes(2), cancellationToken);
        }
        catch (TimeoutException e)
        {
            throw new TimeoutException($"The sender did not start in 2 minutes.{Output}", e);
        }

        if (!_ready.Task.IsCompleted) throw new InvalidOperationException($"The sender stopped before it was ready.{Output}");
    }

    /// <summary>Lets it start its host, which sends the outbox.</summary>
    public Task Send() => _process.StandardInput.WriteLineAsync("send");

    /// <summary>Waits until something is so that only this process can bring about, and fails as soon as it can't any more.</summary>
    public async Task Until(Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        try
        {
            await Wait.Until(
                async () =>
                {
                    // Before the condition, which the process can have met just before it stopped.
                    var stopped = _process.HasExited;
                    if (await condition()) return true;
                    if (!stopped) return false;
                    // Also waits for the rest of its output.
                    await _process.WaitForExitAsync(cancellationToken);
                    throw new InvalidOperationException($"The sender stopped by itself with exit code {_process.ExitCode}.{Output}");
                },
                cancellationToken
            );
        }
        catch (TimeoutException e)
        {
            throw new TimeoutException($"{e.Message} It is {DateTime.UtcNow:HH:mm:ss.fff}, and the sender still runs.{Output}", e);
        }
    }

    public async Task Kill()
    {
        _process.Kill();
        await _process.WaitForExitAsync(CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        await Kill();
        _process.Dispose();
    }

    private string Output => $" Its output:\n{string.Join('\n', _output)}";

    private void Keep(string? line)
    {
        if (line is null) return;
        _output.Enqueue(line);
        if (line.EndsWith(SenderOutput.Ready, StringComparison.Ordinal)) _ready.TrySetResult();
    }
}
