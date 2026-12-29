using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Sdk.Tests.Scaffolding;

/// <summary>
///     What the tests that publish a throwaway application with native AOT share.
/// </summary>
internal static partial class NativeAot
{
    /// <summary>
    ///     Why native AOT can't publish on this machine, if it can't: the ILCompiler links with the platform's native toolchain. On macOS
    ///     <c>/usr/bin/xcrun</c> is there without the Command Line Tools too, so it has to find clang.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The reason to skip the test, or <see langword="null" />.</returns>
    public static async Task<string?> ToolchainMissing(CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsWindows()) return "native AOT needs the Visual Studio C++ tools, which these tests don't look for on Windows";
        if (OperatingSystem.IsMacOS())
        {
            return await XcrunFindsClang(cancellationToken) ? null : "native AOT needs clang, and 'xcrun --find clang' finds none: install the Xcode Command Line Tools";
        }

        string[] linkers = ["/usr/bin/clang", "/usr/bin/gcc", "/usr/local/bin/clang"];
        return linkers.Any(File.Exists) ? null : $"native AOT needs a native linker ({string.Join(", ", linkers)}), and this machine has none";
    }

    /// <summary>
    ///     The trimming and AOT warnings in the output of a publish.
    /// </summary>
    /// <param name="publish">The output of the publish.</param>
    /// <returns>Each warning, once.</returns>
    public static string[] Warnings(string publish) => [.. TrimmingWarning().Matches(publish).Select(z => z.Value).Distinct(StringComparer.Ordinal)];

    /// <summary>
    ///     Runs the native executable of a published project, and returns what it wrote.
    /// </summary>
    /// <param name="folder">The folder it was published to.</param>
    /// <param name="name">The name of the project.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The output of the application.</returns>
    public static async Task<string> Run(string folder, string name, CancellationToken cancellationToken)
    {
        var path = Path.Combine(folder, OperatingSystem.IsWindows() ? $"{name}.exe" : name);
        var psi = new ProcessStartInfo(path) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, };
        using var process = Process.Start(psi)!;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var text = await output + await error;
        return process.ExitCode == 0 ? text : throw new InvalidOperationException($"{path} exited with {process.ExitCode}:{Environment.NewLine}{text}");
    }

    private static async Task<bool> XcrunFindsClang(CancellationToken cancellationToken)
    {
        if (!File.Exists("/usr/bin/xcrun")) return false;
        var psi = new ProcessStartInfo("/usr/bin/xcrun", ["--find", "clang"]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, };
        using var process = Process.Start(psi);
        if (process is null) return false;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        await output;
        await error;
        return process.ExitCode == 0;
    }

    [GeneratedRegex(@"warning IL[23]\d{3}:[^\r\n]*")]
    private static partial Regex TrimmingWarning();
}
