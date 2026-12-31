using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using TUnit.Core.Interfaces;

namespace Sdk.Tests.Scaffolding;

/// <summary>
///     The Azure Functions host (<c>func</c>, of the Azure Functions Core Tools) with one application in it, out of process, as it runs on a
///     developer's machine and, without the tools around it, in Azure.
/// </summary>
internal sealed class FunctionsHost : IAsyncDisposable
{
    private static readonly ConcurrentDictionary<int, bool> _ports = new();

    private readonly Process _process;
    private readonly StringBuilder _output = new();

    private FunctionsHost(Process process) => _process = process;

    /// <summary>The <c>func</c> on the path, if there is one.</summary>
    public static string? Tool { get; } =
        ( Environment.GetEnvironmentVariable("PATH") ?? "" ).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
       .Select(folder => Path.Combine(folder, OperatingSystem.IsWindows() ? "func.exe" : "func"))
       .FirstOrDefault(File.Exists);

    /// <summary>What the host and the application wrote.</summary>
    public string Output
    {
        get
        {
            lock (_output) return _output.ToString();
        }
    }

    public bool HasExited => _process.HasExited;

    /// <summary>Starts the host on an application that was built.</summary>
    /// <param name="folder">The output folder of the application.</param>
    /// <param name="settings">The application's settings.</param>
    public static FunctionsHost Start(string folder, IReadOnlyDictionary<string, string> settings)
    {
        var psi = new ProcessStartInfo(Tool ?? throw new InvalidOperationException("func isn't on the path."), $"start --no-build --dotnet-isolated --verbose --port {FreePort()}")
        {
            WorkingDirectory = folder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        psi.Environment["FUNCTIONS_CORE_TOOLS_TELEMETRY_OPTOUT"] = "1";
        psi.Environment["FUNCTIONS_WORKER_RUNTIME"] = "dotnet-isolated";
        // Its keys in files: there is no storage account.
        psi.Environment["AzureWebJobsSecretStorageType"] = "files";
        foreach (var (name, value) in settings) psi.Environment[name] = value;

        var host = new FunctionsHost(new() { StartInfo = psi });
        host._process.OutputDataReceived += (_, line) => host.Append(line.Data);
        host._process.ErrorDataReceived += (_, line) => host.Append(line.Data);
        host._process.Start();
        host._process.BeginOutputReadLine();
        host._process.BeginErrorReadLine();
        return host;
    }

    /// <summary>Waits until <paramref name="reached" /> is true, and fails with what the host wrote when that takes too long.</summary>
    public async Task Until(Func<bool> reached, CancellationToken cancellationToken, int seconds = 120)
    {
        var waited = Stopwatch.StartNew();
        while (!reached())
        {
            if (_process.HasExited) throw new InvalidOperationException($"The host has stopped. It wrote:{Environment.NewLine}{Output}");
            if (waited.Elapsed > TimeSpan.FromSeconds(seconds)) throw new TimeoutException($"Not reached after {seconds} seconds. The host wrote:{Environment.NewLine}{Output}");
            await Task.Delay(100, cancellationToken);
        }
    }

    /// <summary>Stops the host as Ctrl+C does.</summary>
    public async Task Interrupt(CancellationToken cancellationToken)
    {
        using (var kill = Process.Start("kill", $"-INT {_process.Id}")) await kill.WaitForExitAsync(cancellationToken);
        await Exit(cancellationToken);
    }

    /// <summary>Waits until the host has stopped, and fails with what it wrote when that takes too long.</summary>
    public async Task Exit(CancellationToken cancellationToken)
    {
        try
        {
            await _process.WaitForExitAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(60), cancellationToken);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException($"The host has not stopped. It wrote:{Environment.NewLine}{Output}", exception);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited)
        {
            // With the application, which is a process of its own.
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        _process.Dispose();
    }

    /// <summary>
    ///     A port for a host to listen on, which it does only once the application runs. Not one the system chooses: it hands those out to every
    ///     connection a program opens, and one can take it in the meantime. Those start at 32768 on Linux and at 49152 elsewhere.
    /// </summary>
    private static int FreePort()
    {
        while (true)
        {
            var port = Random.Shared.Next(20000, 32000);
            if (!_ports.TryAdd(port, true)) continue;
            try
            {
                using var free = new TcpListener(IPAddress.Loopback, port);
                free.Start();
                return port;
            }
            catch (SocketException)
            {
                // Another program has it.
            }
        }
    }

    private void Append(string? line)
    {
        if (line is null) return;
        lock (_output) _output.AppendLine(line);
    }
}

/// <summary>
///     Skips what runs in the Azure Functions host on a machine without it. CI installs it for these tests, so there they fail without it.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class NeedsFunctionsHostAttribute() : SkipAttribute("func isn't on the path (see .config/mise.functions.toml)"), ITestDiscoveryEventReceiver
{
    public ValueTask OnTestDiscovered(DiscoveredTestContext context)
    {
        context.AddCategory("Functions");
        return default;
    }

    public override Task<bool> ShouldSkip(TestRegisteredContext context) =>
        Task.FromResult(FunctionsHost.Tool is null && Environment.GetEnvironmentVariable("CI") is not { Length: > 0 });
}
