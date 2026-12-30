using System.Xml.Linq;

namespace Hosting.Tests.Scaffolding;

/// <summary>
///     The projects of the repository by name, as the solution lists them, so that a test finds one wherever its folder is.
/// </summary>
internal static class RepositoryProjects
{
    /// <summary>
    ///     The path of the project named <paramref name="name" />.
    /// </summary>
    /// <param name="root">The root of the repository (the folder with <c>LaunchPad.slnx</c>).</param>
    /// <param name="name">The name of the project file without its extension, which is the package ID of a package.</param>
    /// <returns>The absolute path.</returns>
    /// <exception cref="InvalidOperationException">The solution lists no project of that name, or several.</exception>
    public static string Find(string root, string name)
    {
        var projects = XDocument
                      .Load(Path.Combine(root, "LaunchPad.slnx"))
                      .Descendants("Project")
                      .Select(z => (string)z.Attribute("Path")!)
                      .Where(z => Path.GetFileNameWithoutExtension(z) == name)
                      .ToArray();
        return projects is [var project]
            ? Path.GetFullPath(project, root)
            : throw new InvalidOperationException($"LaunchPad.slnx lists {projects.Length} projects named {name}: {string.Join(", ", projects)}");
    }
}
