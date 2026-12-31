using System.Text.Json.Nodes;

namespace Builds.TestSupport;

/// <summary>
///     The repository the tests run in: where it is, the .NET SDK it builds with, and the package versions it pins, so the throwaway projects
///     use exactly what the repository does.
/// </summary>
public static class Repository
{
    /// <summary>
    ///     The root of the repository, found from the test assembly (the folder with <c>LaunchPad.slnx</c>).
    /// </summary>
    public static string Root { get; } = FindRoot();

    /// <summary>
    ///     The <c>sdk</c> section of the repository's <c>global.json</c>.
    /// </summary>
    public static JsonObject DotnetSdk { get; } = JsonNode.Parse(File.ReadAllText(Path.Combine(Root, "global.json")))!["sdk"]!.AsObject();

    /// <summary>
    ///     The target frameworks the repository declares (<c>LaunchPadTargetFrameworks</c> in <c>Directory.Build.props</c>), oldest first.
    /// </summary>
    public static IReadOnlyList<string> TargetFrameworks { get; } = PinnedPackages.TargetFrameworks(Root);

    /// <summary>
    ///     The target framework the tests run on.
    /// </summary>
    public static string TargetFramework { get; } = FindTargetFramework();

    /// <summary>
    ///     The version <c>Directory.Packages.props</c> pins for <paramref name="packageId" /> on <paramref name="targetFramework" />.
    /// </summary>
    /// <param name="packageId">The package id.</param>
    /// <param name="targetFramework">The target framework, one of <see cref="TargetFrameworks" />.</param>
    /// <returns>The pinned version.</returns>
    public static string PackageVersion(string packageId, string targetFramework) => PinnedPackages.Version(Root, packageId, targetFramework);

    /// <summary>
    ///     The version <c>Directory.Packages.props</c> pins for <paramref name="packageId" /> on <see cref="TargetFramework" />.
    /// </summary>
    /// <param name="packageId">The package id.</param>
    /// <returns>The pinned version.</returns>
    public static string PackageVersion(string packageId) => PackageVersion(packageId, TargetFramework);

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LaunchPad.slnx"))) return directory.FullName;
        }

        throw new InvalidOperationException($"LaunchPad.slnx was not found above {AppContext.BaseDirectory}");
    }

    private static string FindTargetFramework()
    {
        // ".NETCoreApp,Version=v11.0" is the framework the test assembly was compiled for, which stays put when the runtime rolls forward
        var name = AppContext.TargetFrameworkName ?? throw new InvalidOperationException("The test assembly has no target framework");
        return $"net{name[( name.IndexOf("Version=v", StringComparison.Ordinal) + "Version=v".Length )..]}";
    }
}
