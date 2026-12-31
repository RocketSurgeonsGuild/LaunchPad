using System.Text.Json;
using Hosting.Tests.Scaffolding;
using Repository.Tests.Scaffolding;

namespace Repository.Tests.Architecture;

/// <summary>
///     What each package references, those of others included: what an application gets with it. A project has the name of its package.
/// </summary>
/// <param name="references">The references of each package.</param>
internal sealed class PackageGraph(IReadOnlyDictionary<string, IReadOnlyCollection<string>> references)
{
    /// <summary>
    ///     The packages <paramref name="package" /> references itself.
    /// </summary>
    /// <param name="package">The package.</param>
    /// <returns>Their names.</returns>
    public IReadOnlyCollection<string> References(string package) => references.GetValueOrDefault(package) ?? [];

    /// <summary>
    ///     The shortest chain of references from a package to one that is looked for.
    /// </summary>
    /// <param name="package">The package it starts at, which is never looked for itself.</param>
    /// <param name="isMatch">Whether a package is looked for.</param>
    /// <returns>The packages of the chain, both ends included, or <see langword="null" /> if none is reached.</returns>
    public IReadOnlyList<string>? Chain(string package, Func<string, bool> isMatch)
    {
        HashSet<string> seen = [with(StringComparer.OrdinalIgnoreCase), package];
        Queue<string[]> left = new([[package]]);
        while (left.TryDequeue(out var chain))
        {
            foreach (var next in References(chain[^1]).Where(seen.Add))
            {
                if (isMatch(next)) return [.. chain, next];
                left.Enqueue([.. chain, next]);
            }
        }

        return null;
    }

    /// <summary>
    ///     Reads the graph of the repository's packages from what NuGet wrote when they were restored: it has the references the shared files
    ///     add, and those of the packages of others.
    /// </summary>
    /// <param name="projects">The projects, relative to the root.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The graph.</returns>
    public static async Task<PackageGraph> Read(IReadOnlyCollection<string> projects, CancellationToken cancellationToken)
    {
        // CI restored the solution before it runs a test. Elsewhere a project may have changed since, or was never restored.
        if (projects.Any(IsOutdated))
        {
            await DotnetCli.Run("restore LaunchPad.slnx", RepositoryFiles.Root, null, cancellationToken);
            await File.WriteAllTextAsync(Restored, "", cancellationToken);
        }

        Dictionary<string, HashSet<string>> graph = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var project in projects)
        {
            using var assets = JsonDocument.Parse(await File.ReadAllTextAsync(Assets(project), cancellationToken));
            Add(graph, Path.GetFileNameWithoutExtension(project), assets.RootElement);
        }

        return new(graph.ToDictionary(z => z.Key, IReadOnlyCollection<string> (z) => z.Value, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Adds what the <c>project.assets.json</c> of a project says.
    /// </summary>
    /// <param name="graph">The references of each package.</param>
    /// <param name="name">The name of the project.</param>
    /// <param name="assets">The file.</param>
    public static void Add(Dictionary<string, HashSet<string>> graph, string name, JsonElement assets)
    {
        var project = assets.GetProperty("project");

        // What is private to the project, such as an analyzer, no application gets with its package.
        foreach (var framework in project.GetProperty("frameworks").EnumerateObject())
        {
            To(name).UnionWith(Names(framework.Value, "dependencies", "suppressParent"));
            To(name).UnionWith(Names(framework.Value, "frameworkReferences", "privateAssets"));
        }

        foreach (var framework in project.GetProperty("restore").GetProperty("frameworks").EnumerateObject())
        {
            foreach (var reference in framework.Value.GetProperty("projectReferences").EnumerateObject().Where(z => !IsPrivate(z.Value, "privateAssets")))
            {
                To(name).Add(Path.GetFileNameWithoutExtension(reference.Name.Replace('\\', '/')));
            }
        }

        foreach (var library in assets.GetProperty("targets").EnumerateObject().SelectMany(z => z.Value.EnumerateObject()))
        {
            // A project says what it references in a file of its own.
            if (library.Value.GetProperty("type").GetString() != "package") continue;
            var package = To(library.Name.Split('/')[0]);
            if (library.Value.TryGetProperty("dependencies", out var dependencies)) package.UnionWith(dependencies.EnumerateObject().Select(z => z.Name));
            if (library.Value.TryGetProperty("frameworkReferences", out var frameworks)) package.UnionWith(frameworks.EnumerateArray().Select(z => z.GetString()!));
        }

        HashSet<string> To(string package) => graph.TryGetValue(package, out var all) ? all : graph[package] = [with(StringComparer.OrdinalIgnoreCase)];
    }

    private static IEnumerable<string> Names(JsonElement framework, string property, string isPrivate) =>
        framework.TryGetProperty(property, out var references) ? references.EnumerateObject().Where(z => !IsPrivate(z.Value, isPrivate)).Select(z => z.Name) : [];

    // NuGet writes "All" for a package or a project, and "all" for a framework.
    private static bool IsPrivate(JsonElement reference, string property) => reference.TryGetProperty(property, out var value) && string.Equals(value.GetString(), "All", StringComparison.OrdinalIgnoreCase);

    private static string Assets(string project) => Path.Combine(RepositoryFiles.Root, Path.GetDirectoryName(project)!, "obj", "project.assets.json");

    // NuGet doesn't write a file again that is up to date, so this one says when it last looked. One that isn't there has a time long ago.
    private static string Restored => Path.Combine(AppContext.BaseDirectory, "package-graph.restored");

    private static bool IsOutdated(string project)
    {
        var changed = Changed(project);
        return !File.Exists(Assets(project)) || File.GetLastWriteTimeUtc(Assets(project)) < changed && File.GetLastWriteTimeUtc(Restored) < changed;
    }

    private static DateTime Changed(string project) => RepositoryFiles.Tracked.Where(z => z == project || IsShared(z)).Max(z => File.GetLastWriteTimeUtc(Path.Combine(RepositoryFiles.Root, z)));

    // What can change the references of any package: the files at the root and in eng, and those of the SDKs.
    private static bool IsShared(string file) =>
        Path.GetExtension(file) is ".props" or ".targets" && ( !file.Contains('/', StringComparison.Ordinal) || file.StartsWith("eng/", StringComparison.Ordinal) || file.StartsWith("sdk/src/Directory.", StringComparison.Ordinal) )
     || string.Equals(file, "global.json", StringComparison.OrdinalIgnoreCase)
     || string.Equals(file, "nuget.config", StringComparison.OrdinalIgnoreCase);
}
