namespace Builds.TestSupport;

/// <summary>
///     A folder of throwaway projects, each in a folder named after it, that tests build with the <c>dotnet</c> CLI, as a developer does.
/// </summary>
/// <param name="directory">The folder.</param>
/// <param name="targetFramework">The target framework of the projects.</param>
public abstract class ThrowawayFolder(string directory, string targetFramework) : IDisposable
{
    /// <summary>
    ///     The folder.
    /// </summary>
    public string Directory => directory;

    /// <summary>
    ///     The target framework of the projects.
    /// </summary>
    public string TargetFramework => targetFramework;

    /// <summary>
    ///     The packages folder of the machine, which the folders outside the repository only read, as a fallback, so the packages nuget.org has are
    ///     not downloaded again for each of them.
    /// </summary>
    public static string GlobalPackagesFolder { get; } =
        Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

    /// <summary>
    ///     Makes a new folder outside the repository.
    /// </summary>
    /// <param name="name">What it is for: the first word of its name.</param>
    /// <returns>The path, with its symbolic links resolved.</returns>
    public static string CreateTemporary(string name) =>
        System.IO.Directory.CreateDirectory(Path.Combine(ResolveLinks(Path.GetTempPath()), "launchpad-tests", $"{name}-{Guid.NewGuid():N}")).FullName;

    /// <summary>
    ///     Deletes a folder, unless <c>LAUNCHPAD_TESTS_KEEP</c> is set to look at what a failing test built.
    /// </summary>
    /// <param name="directory">The folder.</param>
    public static void Delete(string directory)
    {
        if (Environment.GetEnvironmentVariable("LAUNCHPAD_TESTS_KEEP") is { Length: > 0 }) return;

        try
        {
            System.IO.Directory.Delete(directory, recursive: true);
        }
        catch (IOException)
        {
            // best effort, the system cleans its temporary folder up
        }
    }

    /// <summary>
    ///     Writes a file.
    /// </summary>
    /// <param name="relativePath">The path in the folder.</param>
    /// <param name="content">The content.</param>
    public void WriteFile(string relativePath, string content)
    {
        var path = Path.Combine(Directory, relativePath);
        System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    /// <summary>
    ///     Builds a project.
    /// </summary>
    /// <param name="name">The name of the project.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The output of the build.</returns>
    public virtual Task<string> Build(string name, CancellationToken cancellationToken = default) =>
        DotnetCli.Run($"build \"{ProjectPath(name)}\" --nologo -nodeReuse:false", Directory, BuildEnvironment, cancellationToken);

    /// <summary>
    ///     Runs a project that was built, and returns what it wrote.
    /// </summary>
    /// <param name="name">The name of the project.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The output of the application.</returns>
    public Task<string> Run(string name, CancellationToken cancellationToken = default) => Run(name, "", cancellationToken);

    /// <summary>
    ///     Runs a project that was built with command line arguments, and returns what it wrote.
    /// </summary>
    /// <param name="name">The name of the project.</param>
    /// <param name="arguments">The arguments of the application.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The output of the application.</returns>
    public Task<string> Run(string name, string arguments, CancellationToken cancellationToken = default) =>
        DotnetCli.RunApplication(OutputPath(name, $"{name}.dll"), arguments, Directory, cancellationToken: cancellationToken);

    /// <summary>
    ///     The path of a project.
    /// </summary>
    /// <param name="name">The name of the project.</param>
    /// <returns>The path of its <c>.csproj</c>.</returns>
    public string ProjectPath(string name) => Path.Combine(Directory, name, $"{name}.csproj");

    /// <summary>
    ///     The path of a file the build of a project wrote.
    /// </summary>
    /// <param name="name">The name of the project.</param>
    /// <param name="fileName">The file name.</param>
    /// <returns>The path in its <c>bin</c>.</returns>
    public string OutputPath(string name, string fileName) => Path.Combine(Directory, name, "bin", "Debug", TargetFramework, fileName);

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     The environment variables of the builds.
    /// </summary>
    protected virtual IReadOnlyDictionary<string, string?>? BuildEnvironment => null;

    /// <summary>
    ///     Deletes the folder.
    /// </summary>
    /// <param name="disposing">Whether it is disposed.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing) Delete(Directory);
    }

    /// <summary>
    ///     The path with its symbolic links resolved. macOS keeps its temporary folder behind <c>/var</c>, a link to <c>/private/var</c>:
    ///     MSBuild reports the project of a project reference under the resolved path, and NuGet leaves a project it finds under another
    ///     path than the reference's out of the restore.
    /// </summary>
    private static string ResolveLinks(string path)
    {
        if (OperatingSystem.IsWindows()) return path;

        var resolved = Path.DirectorySeparatorChar.ToString();
        foreach (var segment in path.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            resolved = Path.Combine(resolved, segment);
            if (new DirectoryInfo(resolved).ResolveLinkTarget(returnFinalTarget: true) is { } target) resolved = target.FullName;
        }

        return resolved;
    }
}
