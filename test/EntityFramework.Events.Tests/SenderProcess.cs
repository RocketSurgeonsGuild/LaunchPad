using System.Collections.Concurrent;
using System.Diagnostics;

using EntityFramework.Events.Tests.Sender;

namespace EntityFramework.Events.Tests;

/// <summary>
///     An instance of the application that sends the outbox in a process of its own. What it logs is kept, so a test that waits for it in vain
///     says what it did instead.
/// </summary>
internal sealed class SenderProcess : IAsyncDisposable
{
    private readonly Process _process;
    private readonly ConcurrentQueue<string> _output = [];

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

    /// <summary>Starts an instance on a database whose tables are there.</summary>
    /// <param name="connectionString">The database.</param>
    /// <param name="lease">How long its lease lasts.</param>
    /// <param name="hangAfter">The send it never comes back from, as if the process had died in it.</param>
    public static SenderProcess Start(string connectionString, TimeSpan lease, int hangAfter = int.MaxValue)
    {
        var dotnet = Environment.ProcessPath is { } path && Path.GetFileNameWithoutExtension(path) == "dotnet" ? path : "dotnet";
        var start = new ProcessStartInfo(dotnet) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { typeof(LaunchContext).Assembly.Location, connectionString, lease.ToString(), $"{hangAfter}" }) start.ArgumentList.Add(argument);
        return new(Process.Start(start)!);
    }

    /// <summary>Waits until something is so that only this process can bring about, and fails as soon as it can't any more.</summary>
    public async Task Until(Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        try
        {
            await HostExtensions.Until(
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
        if (line is { }) _output.Enqueue(line);
    }
}
