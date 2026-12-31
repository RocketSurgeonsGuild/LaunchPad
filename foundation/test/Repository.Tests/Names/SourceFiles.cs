using System.Xml.Linq;

namespace Repository.Tests.Names;

/// <summary>
///     A project whose files are LaunchPad's: one below a <c>src</c> folder.
/// </summary>
/// <param name="Path">The path of the project file.</param>
/// <param name="IsPackage">Whether it makes a package.</param>
internal sealed record SourceProject(string Path, bool IsPackage)
{
    /// <summary>The folder, with a slash at its end.</summary>
    public string Folder { get; } = Path[..( Path.LastIndexOf('/') + 1 )];

    /// <summary>The name of its assembly and the ID of its package: that of the project file, as no project sets another.</summary>
    public string AssemblyName { get; } = System.IO.Path.GetFileNameWithoutExtension(Path);
}

/// <summary>
///     The tracked files below the <c>src</c> folders, wherever those are, and the projects they belong to.
/// </summary>
internal sealed class SourceFiles
{
    private SourceFiles(IReadOnlyDictionary<string, string> all, IReadOnlyList<SourceProject> projects)
    {
        All = all;
        Projects = projects;
    }

    /// <summary>The text of each file, by its path.</summary>
    public IReadOnlyDictionary<string, string> All { get; }

    /// <summary>The projects of the solution.</summary>
    public IReadOnlyList<SourceProject> Projects { get; }

    /// <summary>
    ///     Reads the files.
    /// </summary>
    /// <param name="tracked">The path of every tracked file.</param>
    /// <param name="solution">The path of every project of the solution.</param>
    /// <param name="read">Reads a file.</param>
    /// <returns>The files.</returns>
    public static SourceFiles Read(IEnumerable<string> tracked, IEnumerable<string> solution, Func<string, string> read)
    {
        string[] kinds = [".cs", ".cs.template", ".props", ".targets", ".csproj"];
        var all = tracked.Where(z => $"/{z}".Contains("/src/", StringComparison.Ordinal) && kinds.Any(kind => z.EndsWith(kind, StringComparison.Ordinal)))
                         .ToDictionary(z => z, read, StringComparer.Ordinal);
        var projects = solution.Where(all.ContainsKey).Select(z => new SourceProject(z, IsPackage(XDocument.Parse(all[z])))).ToArray();
        return new(all, projects);
    }

    /// <summary>
    ///     The files with another text for one of them.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="change">Changes the text.</param>
    /// <returns>The files.</returns>
    public SourceFiles With(string path, Func<string, string> change) =>
        new(new Dictionary<string, string>(All, StringComparer.Ordinal) { [path] = change(All[path]) }, Projects);

    /// <summary>
    ///     The files and one more.
    /// </summary>
    /// <param name="path">The path of the new file.</param>
    /// <param name="text">Its text.</param>
    /// <returns>The files.</returns>
    public SourceFiles Add(string path, string text) => new(new Dictionary<string, string>(All, StringComparer.Ordinal) { { path, text } }, Projects);

    /// <summary>
    ///     The project a file belongs to: the one whose folder it is in.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The project, or <see langword="null" /> for a file several projects compile, such as <c>foundation/src/Shared</c>.</returns>
    public SourceProject? ProjectOf(string path) =>
        Projects.Where(z => path.StartsWith(z.Folder, StringComparison.Ordinal)).MaxBy(z => z.Folder.Length);

    // eng/Source.props makes every project one
    private static bool IsPackage(XDocument project) => !project.Descendants("IsPackable").Any(z => z.Value == "false");
}
