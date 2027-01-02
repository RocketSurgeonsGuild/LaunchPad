using System.Text.RegularExpressions;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The path filters of CI, the test projects its jobs share out and the exclusions of the linters, which all go quiet when they match nothing.
/// </summary>
public partial class PathPatternTests
{
    // What an exclusion may be about although Git tracks no such file: what a tool or a build writes.
    private static readonly string[] Untracked =
    [
        "**/obj/**/*", "**/bin/**/*", ".git/**/*", ".vs/**/*", ".copilot/**/*", ".squad/**/*", ".copilot/", ".squad/", ".github/copilot-instructions.md",
        "**/*.received.*", "!!**/*.received.*", "**/*.g.cs", "docs/src/data/api/", "!!docs/src/data/api",
    ];

    [Test]
    public async Task Should_Match_A_Tracked_File_With_Every_Pattern()
    {
        await PathPatterns.All.Count(z => z.Use == PatternUse.PathFilter).Should().BeGreaterThan(20);
        await PathPatterns.All.Count(z => z.Use == PatternUse.TestProjects).Should().BeGreaterThan(3);
        await PathPatterns.All.Count(z => z.Use == PatternUse.Exclusion).Should().BeGreaterThan(20);

        await Unmatched(PathPatterns.All).Should().BeEmpty();
    }

    [Test]
    [Arguments(".github/workflows/samples.yml", "- '**/src/Grpc/**'", "- 'src/Gone/**'", ".github/workflows/samples.yml, api-aot: 'src/Gone/**' matches no tracked file")]
    [Arguments(".github/workflows/sync-labels.yml", "- .github/labels.yml", "- .github/gone.yml", ".github/workflows/sync-labels.yml, on.push.paths: '.github/gone.yml' matches no tracked file")]
    [Arguments(".github/workflows/build.yml", "'**/Hosting.Tests/**'", "'test/Gone.Tests/**'", ".github/workflows/build.yml, ExcludeTests__1: 'test/Gone.Tests/**' matches no project of the solution")]
    [Arguments("build/appsettings.yaml", "- '**/Sdk.Tests/**'", "- test/Gone.Tests/**", "build/appsettings.yaml, testOrder: 'test/Gone.Tests/**' matches no project of the solution")]
    [Arguments("biome.json", "!!**/Events.AsyncApi.Tests/Schema", "!!test/Gone.Tests/Schema", "biome.json, files.includes: '!!test/Gone.Tests/Schema' matches no tracked file")]
    [Arguments(".oxfmtrc.json", "**/wwwroot/lib/", "sample/Gone/", ".oxfmtrc.json, ignorePatterns: 'sample/Gone/' matches no tracked file")]
    [Arguments(".codacy.yml", "- '*/test/**'", "- 'gone/**'", ".codacy.yml, exclude_paths: 'gone/**' matches no tracked file")]
    [Arguments(".config/hk.pkl", "**/Sample.Graphql.Tests/schema.graphql", "test/Gone/schema.graphql", ".config/hk.pkl, exclude: 'test/Gone/schema.graphql' matches no tracked file")]
    public async Task Should_Name_A_Pattern_That_Matches_Nothing(string file, string pattern, string madeUp, string message)
    {
        var text = RepositoryFiles.Read(file);
        await text.Should().Contain(pattern);

        await Unmatched(PathPatterns.Read(file, text.Replace(pattern, madeUp, StringComparison.Ordinal))).Should().BeEquivalentTo([message]);
    }

    [Test]
    public async Task Should_Leave_Out_The_Folder_The_Api_Reference_Is_Written_To()
    {
        // Git tracks nothing in it, so the task that writes it says where it is.
        var output = ApiReferenceOutput().Match(RepositoryFiles.Read(".config/mise.toml")).Groups[1].Value;

        await output.Should().NotBeEmpty();
        foreach (var file in new[] { "biome.json", ".oxfmtrc.json" })
        {
            await PathPatterns.All.Where(z => z.File == file && z.Matches($"{output}/index.json")).Should().NotBeEmpty();
        }
    }

    [Test]
    public async Task Should_Match_The_Same_Files_When_A_Project_Moves_To_Another_Top_Folder()
    {
        // grpc/src/Grpc/X.cs as it would be in an area that doesn't exist
        var moved = RepositoryFiles
                   .Tracked.Select(path => (Path: path, Project: ProjectFile().Match(path)))
                   .Where(z => z.Project.Success && !z.Path.StartsWith("docs/", StringComparison.Ordinal))
                   .Select(z => (z.Path, Moved: $"elsewhere/{z.Project.Groups[1].Value}"))
                   .ToArray();
        await moved.Length.Should().BeGreaterThan(1000);

        var different = from pattern in PathPatterns.All
                        let files = moved.Where(z => pattern.Matches(z.Path) != pattern.Matches(z.Moved)).ToArray()
                        where files.Length > 0
                        select $"{pattern} doesn't treat {files[0].Path} and {files[0].Moved} alike";
        await different.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Find_The_Coverage_Settings_Of_The_Pipeline()
    {
        // Without them the coverage is that of every assembly the tests load.
        var settings = $"{PathPatterns.Yaml(RepositoryFiles.Read("build/appsettings.yaml"))["runSettings"]}";
        await RepositoryFiles.Tracked.Should().Contain(settings);
    }

    [Test]
    public async Task Should_Not_Run_A_Sample_Job_For_The_Docs()
    {
        var filters = PathPatterns.All.Where(z => z.File == ".github/workflows/samples.yml").GroupBy(z => z.Setting).ToDictionary(z => z.Key, z => z.ToArray());
        await filters.Keys.Should().BeEquivalentTo(["samples", "api-aot"]);

        var docs = RepositoryFiles.Tracked.Where(z => z.StartsWith("docs/", StringComparison.Ordinal) || !z.Contains('/', StringComparison.Ordinal) && z.EndsWith(".md", StringComparison.Ordinal)).ToArray();
        await docs.Should().Contain("AGENTS.md");
        await docs.Count(z => z.StartsWith("docs/src/", StringComparison.Ordinal)).Should().BeGreaterThan(20);

        await filters.SelectMany(filter => docs.Where(z => PathPatterns.Counts(filter.Value, z)).Select(z => $"{filter.Key}: {z}")).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Run_Each_Suite_The_Pipeline_Leaves_Out_In_A_Job_Of_Its_Own()
    {
        const string build = ".github/workflows/build.yml";
        var leftOut = PathPatterns.All.Where(z => z.File == build && z.Use == PatternUse.TestProjects).ToArray();
        var jobs = PathPatterns
                  .Mappings(PathPatterns.Yaml(RepositoryFiles.Read(build)))
                  .Where(z => z.Children.ContainsKey("project") && z.Children.ContainsKey("tools"))
                  .Select(z => $"{z["project"]}");

        // The showcase is a solution of its own, which the pipeline never builds: its suite has a job and nothing to leave out.
        var outside = RepositoryFiles.Tracked.Where(z => z.StartsWith("showcase/", StringComparison.Ordinal) && z.EndsWith(".Tests.csproj", StringComparison.Ordinal));

        await RepositoryFiles
             .SolutionProjects.Where(z => leftOut.Any(pattern => pattern.Matches(z)))
             .Concat(outside)
             .Select(Path.GetFileNameWithoutExtension)
             .Should()
             .BeEquivalentTo(jobs!);
    }

    private static IEnumerable<string> Unmatched(IEnumerable<PathPattern> patterns) =>
        from pattern in patterns
        where pattern.Use != PatternUse.Exclusion || !Untracked.Contains(pattern.Text)
        let project = pattern.Use == PatternUse.TestProjects
        where !( project ? RepositoryFiles.SolutionProjects : RepositoryFiles.Tracked ).Any(pattern.Matches)
        select $"{pattern} matches no {( project ? "project of the solution" : "tracked file" )}";

    [GeneratedRegex(@"api-reference [^""]*--output (\S+?)[\s""]")]
    private static partial Regex ApiReferenceOutput();

    // Not the tests of the samples, which stay below sample/.
    [GeneratedRegex("^(?!sample/)[^/.]+/((?:src|test)/.+)$")]
    private static partial Regex ProjectFile();
}
