#!/usr/bin/env dotnet
#:package Microsoft.Build
#:package Microsoft.Build.Framework
#:package Microsoft.Build.Locator
#:property PublishAot=false

// Writes a solution filter for each area of the repository (foundation.slnf, ...): the projects of the area, with their tests, and every project
// they build on. MSBuild says what those are, as the LaunchPad SDK adds references to the samples that are in no project file.
// With --check it writes nothing, and fails when a filter isn't what it would write. A folder after that has the filters to check, for the test
// of this check.
using System.Text;
using Microsoft.Build.Exceptions;
using Microsoft.Build.Locator;

const string Command = "mise run filters";

if (args is not ([] or ["--check"] or ["--check", _]))
{
    Console.Error.WriteLine("Usage: dotnet run build/evaluation/write-solution-filters.cs [-- --check [folder]]");
    return 1;
}

var root = new DirectoryInfo(Environment.CurrentDirectory);
while (root is not null && !File.Exists(Path.Combine(root.FullName, Filters.Solution))) root = root.Parent;
if (root is null)
{
    Console.Error.WriteLine($"{Filters.Solution} is in no folder above {Environment.CurrentDirectory}.");
    return 1;
}

var check = args.Length > 0;
var folder = args is [_, var other] ? Path.GetFullPath(other) : root.FullName;
// The SDK global.json asks for, as dotnet build uses.
Environment.CurrentDirectory = root.FullName;
MSBuildLocator.RegisterInstance(MSBuildLocator.QueryVisualStudioInstances(new() { DiscoveryTypes = DiscoveryType.DotNetSdk, WorkingDirectory = root.FullName }).First());

(string File, string Text)[] filters;
try
{
    // All of them before the first is written, so that a mistake leaves them as they were.
    filters = [.. Filters.Create(root.FullName, Console.WriteLine)];
}
catch (Exception exception) when (Mistakes(exception) is { Length: > 0 } mistakes)
{
    foreach (var mistake in mistakes) Console.Error.WriteLine(mistake);
    return 1;
}

var outdated = 0;
foreach (var (file, text) in filters)
{
    var path = Path.Combine(folder, file);
    // Git may have checked the file out with other line endings.
    if (File.Exists(path) && File.ReadAllText(path).ReplaceLineEndings("\n") == text) continue;
    outdated++;
    if (check)
    {
        Console.Error.WriteLine($"{file} is out of date or was edited by hand. Run `{Command}` and commit what it writes.");
        continue;
    }

    File.WriteAllText(path, text);
    Console.WriteLine($"wrote {file}");
}

return check && outdated > 0 ? 1 : 0;

// What is wrong with a project or the solution, or nothing for a fault of this script, which keeps its stack trace.
static string[] Mistakes(Exception exception) =>
    exception switch
    {
        AggregateException several when several.Flatten().InnerExceptions.Select(Mistakes).ToArray() is var each && each.All(z => z.Length > 0) => [.. each.SelectMany(z => z).Distinct()],
        InvalidProjectFileException or InvalidOperationException => [exception.Message],
        _ => [],
    };

// Apart from the code above, which has to find MSBuild before anything of it is loaded.
static class Filters
{
    public const string Solution = "LaunchPad.slnx";

    private const string Paths = "eng/Paths.props";

    public static IEnumerable<(string File, string Text)> Create(string root, Action<string> log)
    {
        // The projects of sample/Sample.Sdk aren't in the solution, so they are in no filter.
        var solution = System.Xml.Linq.XDocument.Load(Path.Combine(root, Solution)).Descendants("Project").Select(z => z.Attribute("Path")!.Value).ToArray();
        var areas = Areas(root);
        if (solution.FirstOrDefault(z => !areas.Any(area => z.StartsWith(area.Folder, StringComparison.Ordinal))) is { } stray)
        {
            throw new InvalidOperationException($"{stray} is in no area, so no filter would have it. {Paths} says where the areas are.");
        }

        var (references, tests) = Evaluate(root, solution);
        foreach (var (name, folder) in areas)
        {
            var own = solution.Where(z => z.StartsWith(folder, StringComparison.Ordinal)).ToArray();
            if (name == "foundation")
            {
                var wide = SeveralAreas(own, folder, references, tests);
                own = [.. own.Except(wide)];
                log($"{name}.slnf leaves out {wide.Count} projects: those that reference another area, directly or not, and what only they use.");
                foreach (var project in wide.Order(StringComparer.Ordinal)) log($"  {project}");
            }

            var projects = own.SelectMany(z => References(z, references).Append(z)).Distinct().Order(StringComparer.Ordinal).ToArray();
            if (projects.Except(solution).FirstOrDefault() is { } missing) throw new InvalidOperationException($"{missing} is referenced and not in {Solution}. Add it there.");
            log($"{name}.slnf has {projects.Length} of {solution.Length} projects");
            yield return ($"{name}.slnf", Write(projects));
        }
    }

    // The areas and their folders, from the properties project files name them by: GrpcSource is grpc/src/, and SampleSource sample/.
    private static (string Name, string Folder)[] Areas(string root)
    {
        const string Source = "Source";
        using var projects = new Microsoft.Build.Evaluation.ProjectCollection();
        return [
            .. projects
              .LoadProject(Path.Combine(root, Paths))
              .Properties.Where(z => !z.IsImported && z.Xml is { } && z.Name.EndsWith(Source, StringComparison.Ordinal))
              .Select(z => (Name: z.Name[..^Source.Length].ToLowerInvariant(), Folder: Path.GetRelativePath(root, z.EvaluatedValue).Replace('\\', '/').TrimEnd('/')))
              .Select(z => (z.Name == "sample" ? "samples" : z.Name, ( z.Folder.EndsWith("/src", StringComparison.Ordinal) ? z.Folder[..^"/src".Length] : z.Folder ) + "/")),
        ];
    }

    // foundation/test also has the tests that cover several areas: those that reference a project outside foundation. The applications and
    // libraries that nothing but these tests uses go with them. (One that nothing references is run by a script, and stays.)
    private static HashSet<string> SeveralAreas(string[] own, string folder, IReadOnlyDictionary<string, HashSet<string>> references, IReadOnlySet<string> tests)
    {
        var wide = own.Where(z => References(z, references).Any(reference => !reference.StartsWith(folder, StringComparison.Ordinal))).ToHashSet(StringComparer.Ordinal);
        var support = own.Where(z => z.StartsWith($"{folder}test/", StringComparison.Ordinal) && !tests.Contains(z)).ToArray();
        while (support.FirstOrDefault(z => !wide.Contains(z) && Users(z) is { Length: > 0 } users && users.All(wide.Contains)) is { } project) wide.Add(project);
        return wide;

        string[] Users(string project) => [.. references.Where(z => z.Value.Contains(project)).Select(z => z.Key)];
    }

    // What a project references, and what that references.
    private static HashSet<string> References(string project, IReadOnlyDictionary<string, HashSet<string>> references)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        var next = new Stack<string>([project]);
        while (next.TryPop(out var current))
        {
            foreach (var reference in references[current].Where(found.Add)) next.Push(reference);
        }

        return found;
    }

    // What each project references itself, and which projects are test projects.
    private static (Dictionary<string, HashSet<string>> References, HashSet<string> Tests) Evaluate(string root, IEnumerable<string> projects)
    {
        // A project for several frameworks is a node for itself and one for each framework, and references itself here.
        var graph = new Microsoft.Build.Graph.ProjectGraph(projects.Select(z => Path.Combine(root, z)));
        var nodes = graph.ProjectNodes.ToLookup(Name);
        return (
            nodes.ToDictionary(z => z.Key, z => z.SelectMany(node => node.ProjectReferences).Select(Name).Where(name => name != z.Key).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal),
            [.. nodes.Where(z => z.Any(node => node.ProjectInstance.GetPropertyValue("IsTestProject") == "true")).Select(z => z.Key)]
        );

        string Name(Microsoft.Build.Graph.ProjectGraphNode node) => Path.GetRelativePath(root, node.ProjectInstance.FullPath).Replace('\\', '/');
    }

    // As Visual Studio writes it. MSBuild reads the backslashes on every system.
    private static string Write(string[] projects)
    {
        var text = new StringBuilder();
        text.Append("{\n  \"solution\": {\n    \"path\": \"").Append(Solution).Append("\",\n    \"projects\": [\n");
        text.AppendJoin(",\n", projects.Select(z => $"      \"{z.Replace("/", @"\\")}\"")).Append("\n    ]\n  }\n}\n");
        return text.ToString();
    }
}
