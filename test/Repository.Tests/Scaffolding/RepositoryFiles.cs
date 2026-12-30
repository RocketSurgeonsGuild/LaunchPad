using System.Diagnostics;
using System.Xml.Linq;

namespace Repository.Tests.Scaffolding;

/// <summary>
///     The repository the tests run in: where it is and which files Git tracks.
/// </summary>
internal static class RepositoryFiles
{
    /// <summary>
    ///     The root of the repository, found from the test assembly (the folder with <c>LaunchPad.slnx</c>).
    /// </summary>
    public static string Root { get; } = FindRoot();

    /// <summary>
    ///     The path of every tracked file, relative to <see cref="Root" /> and with forward slashes, as Git, the CI filters and the linters write it.
    /// </summary>
    public static IReadOnlyList<string> Tracked { get; } = ListTracked();

    /// <summary>
    ///     The path of every project of the solution, as <see cref="Tracked" />.
    /// </summary>
    public static IReadOnlyList<string> SolutionProjects { get; } =
        [.. XDocument.Load(Path.Combine(Root, "LaunchPad.slnx")).Descendants("Project").Select(z => z.Attribute("Path")!.Value)];

    /// <summary>
    ///     The text of a file.
    /// </summary>
    /// <param name="path">The path, relative to <see cref="Root" />.</param>
    /// <returns>The text.</returns>
    public static string Read(string path) => File.ReadAllText(Path.Combine(Root, path));

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LaunchPad.slnx"))) return directory.FullName;
        }

        throw new InvalidOperationException($"LaunchPad.slnx was not found above {AppContext.BaseDirectory}");
    }

    private static string[] ListTracked()
    {
        // -z: names as they are, where Git would quote one with a character outside ASCII
        var start = new ProcessStartInfo("git", ["ls-files", "-z"]) { WorkingDirectory = Root, RedirectStandardOutput = true, UseShellExecute = false };
        using var git = Process.Start(start)!;
        var output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        var files = output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        return git.ExitCode == 0 && files.Length > 0 ? files : throw new InvalidOperationException($"git ls-files exited with {git.ExitCode} and listed {files.Length} files in {Root}");
    }
}
