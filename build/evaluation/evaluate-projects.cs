#!/usr/bin/env dotnet
#:package Microsoft.Build
#:package Microsoft.Build.Framework
#:package Microsoft.Build.Locator
#:property PublishAot=false

// Writes what MSBuild evaluates for every project of the repository: each property and item, one text file for a project. Two such folders,
// from before and after a change, say what the change did to the build. CONTRIBUTING.md says how to compare them.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Microsoft.Build.Locator;

if (args is not [var output] || output.StartsWith('-'))
{
    Console.Error.WriteLine("Usage: dotnet run build/evaluation/evaluate-projects.cs -- <folder>");
    return 1;
}

var root = Git("rev-parse --show-toplevel", ".")[0];
output = Path.GetFullPath(output);
if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
{
    Console.Error.WriteLine($"{output} is not empty.");
    return 1;
}

Directory.CreateDirectory(output);
// MSBuild has a property for the folder it is started in.
Environment.CurrentDirectory = root;
// The SDK global.json asks for, as dotnet build uses.
var sdk = MSBuildLocator.QueryVisualStudioInstances(new() { DiscoveryTypes = DiscoveryType.DotNetSdk, WorkingDirectory = root }).First();
MSBuildLocator.RegisterInstance(sdk);
// Not those of sample/Sample.Sdk: they stand for an application outside the repository, and can't be read before LaunchPad's packages are packed.
var projects = Git("ls-files *.csproj", root).Where(z => File.Exists(Path.Combine(root, z)) && !z.StartsWith("sample/Sample.Sdk/", StringComparison.Ordinal)).ToArray();
if (projects.Length == 0)
{
    Console.Error.WriteLine($"Git tracks no project in {root}.");
    return 1;
}

var failed = Evaluation.Write(root, projects, output);
Console.WriteLine($"{projects.Length - failed} projects -> {output}");
return failed == 0 ? 0 : 1;

string[] Git(string arguments, string folder)
{
    using var git = Process.Start(new ProcessStartInfo("git", arguments) { WorkingDirectory = folder, RedirectStandardOutput = true, UseShellExecute = false })!;
    var text = git.StandardOutput.ReadToEnd();
    git.WaitForExit();
    return text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

// Apart from the code above, which has to find MSBuild before anything of it is loaded.
static class Evaluation
{
    public static int Write(string root, string[] projects, string output)
    {
        var failures = new ConcurrentBag<string>();
        (string, string)[] folders =
        [
            (root + "/", "{root}/"), (root, "{root}"),
            // MSBuildProjectDirectoryNoRoot
            (root.TrimStart('/'), "{root}"),
            (( Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages") ), "{packages}"),
        ];
        Parallel.ForEach(
            projects,
            new() { MaxDegreeOfParallelism = 4 },
            path =>
            {
                try
                {
                    var text = new StringBuilder();
                    foreach (var framework in Frameworks(root, path)) Describe(text, root, path, framework, folders);
                    File.WriteAllText(Path.Combine(output, Path.GetFileNameWithoutExtension(path) + ".txt"), text.ToString());
                }
                catch (Microsoft.Build.Exceptions.InvalidProjectFileException exception)
                {
                    failures.Add(path);
                    Console.Error.WriteLine($"{path}: {exception.Message}");
                }
            }
        );
        return failures.Count;
    }

    private static string[] Frameworks(string root, string path)
    {
        using var projects = new Microsoft.Build.Evaluation.ProjectCollection();
        var project = projects.LoadProject(Path.Combine(root, path));
        // A project for several frameworks has its items only in the build of one of them.
        return project.GetPropertyValue("TargetFrameworks") is { Length: > 0 } frameworks && project.GetPropertyValue("TargetFramework") is { Length: 0 }
            ? frameworks.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [""];
    }

    private static void Describe(StringBuilder text, string root, string path, string framework, (string, string)[] folders)
    {
        using var projects = new Microsoft.Build.Evaluation.ProjectCollection(framework.Length > 0 ? new Dictionary<string, string> { ["TargetFramework"] = framework } : []);
        var project = projects.LoadProject(Path.Combine(root, path));
        text.AppendLine($"# {path} {framework}".TrimEnd());
        foreach (var property in project.Properties.Where(z => !z.IsEnvironmentProperty).OrderBy(z => z.Name, StringComparer.OrdinalIgnoreCase))
        {
            text.AppendLine($"{property.Name} = {Normalize(property.EvaluatedValue)}");
        }

        foreach (var item in project.Items.Select(z => $"@{z.ItemType} {Include(z)}{string.Concat(z.Metadata.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).Select(m => $" {m.Name}={Normalize(m.EvaluatedValue)}"))}").Order(StringComparer.Ordinal))
        {
            text.AppendLine(item);
        }

        // A path that leaves the project, or that has .. in it, is written from the root, so that it says the same wherever the project is.
        string Include(Microsoft.Build.Evaluation.ProjectItem item) =>
            item.EvaluatedInclude.Replace('\\', '/') is var path && ( path.StartsWith("../", StringComparison.Ordinal) || ( Path.IsPathRooted(path) && path.Contains("/../", StringComparison.Ordinal) ) )
                ? Normalize(Path.GetFullPath(path, project.DirectoryPath))
                : Normalize(item.EvaluatedInclude);

        string Normalize(string value)
        {
            foreach (var (folder, name) in folders) value = value.Replace(folder, name, StringComparison.OrdinalIgnoreCase);
            return value.ReplaceLineEndings(" ");
        }
    }
}
