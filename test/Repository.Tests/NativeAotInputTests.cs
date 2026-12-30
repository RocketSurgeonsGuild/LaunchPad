using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hosting.Tests.Scaffolding;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The native AOT job of samples.yml runs for a change to what its filter names. This asks MSBuild what the job really builds from.
/// </summary>
public partial class NativeAotInputTests
{
    private static readonly string Script = RepositoryFiles.Tracked.Single(z => $"/{z}".EndsWith("/test/Api/Aot/verify.sh", StringComparison.Ordinal));

    // What compiles, and what decides how: files with one of these are inputs wherever they are.
    private const string Items = "-getItem:ProjectReference -getItem:Compile -getItem:Content -getItem:EmbeddedResource -getItem:AdditionalFiles -getItem:EditorConfigFiles -getItem:Protobuf";

    // MSBuild and mise read these without any project naming them.
    private static readonly string[] Toolchain = ["global.json", "NuGet.config", ".config/mise.toml", Script, ".github/workflows/samples.yml"];

    [Test]
    public async Task Should_Run_The_Native_Aot_Job_For_Every_Input_Of_Its_Build(CancellationToken cancellationToken)
    {
        var filter = PathPatterns.All.Where(z => z is { File: ".github/workflows/samples.yml", Setting: "api-aot" }).ToArray();
        var inputs = await Inputs(BuiltByScript(RepositoryFiles.Read(Script)), cancellationToken);

        // Of every kind the filter once left out.
        await inputs.Keys.Where(z => z.EndsWith("/Shared/MediatorLibraries.cs", StringComparison.Ordinal)).Should().NotBeEmpty();
        await inputs.Keys.Where(z => z.EndsWith("src/Directory.Build.props", StringComparison.Ordinal)).Should().NotBeEmpty();
        await inputs.Keys.Should().Contain("Dovetail.Packages.props");
        await inputs.Keys.Where(z => z.EndsWith("/Rocket.Surgery.LaunchPad.Foundation.Tasks.csproj", StringComparison.Ordinal)).Should().NotBeEmpty();

        await Missed(filter, inputs).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Name_A_Project_The_Filter_Leaves_Out(CancellationToken cancellationToken)
    {
        var filter = PathPatterns.All.Where(z => z is { File: ".github/workflows/samples.yml", Setting: "api-aot" } && z.Text != "**/src/Foundation.Tasks/**").ToArray();
        var inputs = await Inputs(RepositoryFiles.SolutionProjects.Where(z => z.EndsWith("/Authorization.Aot.csproj", StringComparison.Ordinal)), cancellationToken);

        var missed = Missed(filter, inputs).ToArray();

        await missed.Should().NotBeEmpty();
        await missed.Should().All(z => z.Contains("/Foundation.Tasks/", StringComparison.Ordinal));
    }

    [Test]
    public async Task Should_Find_The_Projects_The_Script_Builds()
    {
        await BuiltByScript(RepositoryFiles.Read(Script))
             .Select(z => Path.GetFileNameWithoutExtension(z))
             .Should()
             .BeEquivalentTo(["Packages.Aot", "Authorization.Aot", "Api.Aot.Server", "AzureServiceBus.Tests.Broker", "Api.Aot.Application"]);
    }

    private static IEnumerable<string> Missed(IReadOnlyCollection<PathPattern> filter, IReadOnlyDictionary<string, string> inputs) =>
        inputs.Where(z => !PathPatterns.Counts(filter, z.Key)).OrderBy(z => z.Key, StringComparer.Ordinal).Select(z => $"no pattern of api-aot matches {z.Key}, an input of {z.Value}");

    private static string[] BuiltByScript(string script) =>
    [
        .. DotnetBuild()
          .Matches(script)
          .Select(z => z.Groups["name"].Value)
          .Distinct()
          .Select(name => RepositoryFiles.SolutionProjects.Single(z => z.EndsWith($"/{name}.csproj", StringComparison.Ordinal))),
    ];

    // Each tracked file the projects and what they reference are built from, with the project that has it.
    private static async Task<IReadOnlyDictionary<string, string>> Inputs(IEnumerable<string> projects, CancellationToken cancellationToken)
    {
        var tracked = RepositoryFiles.Tracked.ToHashSet(StringComparer.Ordinal);
        var inputs = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Toolchain) inputs[file] = Script;

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var next = projects.ToArray(); next.Length > 0;)
        {
            seen.UnionWith(next);
            var references = new ConcurrentBag<string>();
            await Parallel.ForEachAsync(
                next,
                new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
                async (project, token) =>
                {
                    var (files, projectReferences) = await Evaluate(project, token);
                    foreach (var file in files.Where(tracked.Contains)) inputs.TryAdd(file, project);
                    foreach (var reference in projectReferences) references.Add(reference);
                }
            );
            next = [.. references.Distinct().Except(seen)];
        }

        return inputs;
    }

    private static async Task<(IReadOnlyCollection<string> Files, IReadOnlyCollection<string> References)> Evaluate(string project, CancellationToken cancellationToken)
    {
        using var outer = await GetJson($"\"{project}\" -getProperty:TargetFramework -getProperty:TargetFrameworks", cancellationToken);
        var properties = outer.RootElement.GetProperty("Properties");
        // A project for several frameworks says what it references only for one of them.
        var frameworks = properties.GetProperty("TargetFrameworks").GetString()!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var framework = properties.GetProperty("TargetFramework").GetString() is { Length: 0 } && frameworks.Length > 0 ? $" -p:TargetFramework={frameworks[^1]}" : "";

        using var inner = await GetJson($"\"{project}\"{framework} {Items}", cancellationToken);
        var items = inner.RootElement.GetProperty("Items");
        var files = items.EnumerateObject().SelectMany(z => Paths(z.Value)).ToHashSet(StringComparer.Ordinal);

        // The project as MSBuild sees it, with every import in its place, after a line with the path of the file.
        var preprocessed = await DotnetCli.Run($"msbuild \"{project}\"{framework} -nologo -preprocess", RepositoryFiles.Root, null, cancellationToken);
        foreach (var line in preprocessed.Split('\n', StringSplitOptions.TrimEntries))
        {
            if (line.StartsWith(RepositoryFiles.Root, StringComparison.Ordinal) && Relative(line) is { } import) files.Add(import);
        }

        return (files, [.. Paths(items.GetProperty("ProjectReference"))]);
    }

    private static async Task<JsonDocument> GetJson(string arguments, CancellationToken cancellationToken)
    {
        var output = await DotnetCli.Run($"msbuild -nologo {arguments}", RepositoryFiles.Root, null, cancellationToken);
        // after anything the SDK resolver logs
        return JsonDocument.Parse(output[output.IndexOf('{', StringComparison.Ordinal)..]);
    }

    private static IEnumerable<string> Paths(JsonElement items) => items.EnumerateArray().Select(z => Relative(z.GetProperty("FullPath").GetString()!)).OfType<string>();

    private static string? Relative(string path) =>
        Path.GetRelativePath(RepositoryFiles.Root, path).Replace('\\', '/') is var relative && !relative.StartsWith("..", StringComparison.Ordinal) ? relative : null;

    // dotnet publish Packages.Aot, and git ls-files ':(glob)**/AzureServiceBus.Tests.Broker.csproj' of one it builds from a variable
    [GeneratedRegex(@"^\s*dotnet (?:build|publish) (?<name>[\w.]+)|\*\*/(?<name>[\w.]+)\.csproj", RegexOptions.Multiline)]
    private static partial Regex DotnetBuild();
}
