using System.Text.RegularExpressions;

using Build;

using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>The parts of LaunchPad that are tested with mutations, and what is read from Stryker's report.</summary>
public partial class MutationTestTests
{
    private static readonly MutationRun Run = new("Rocket.Surgery.LaunchPad.Foundation", ["**/Idempotency/**/*.cs"], "Idempotency.Tests");
    private static readonly MutationPart Part = new("idempotency", [Run], ["LaunchPadIdempotencyBehavior"], ["What a generator writes."]);

    /// <summary>A pattern or a project that was renamed would leave a part out of the report.</summary>
    [Test]
    public async Task Should_Find_The_Files_And_The_Projects_Of_Each_Part()
    {
        foreach (var run in MutationTests.Parts.SelectMany(z => z.Runs))
        {
            var folder = Path.GetDirectoryName(Project(run.Project))! + "/";
            foreach (var tests in run.TestProjects) await RepositoryFiles.Read(Project(tests)).Should().Contain($"{run.Project}.csproj");
            string[] sources = [.. RepositoryFiles.Tracked.Where(z => z.StartsWith(folder, StringComparison.Ordinal) && z.EndsWith(".cs", StringComparison.Ordinal))];
            // One that leaves files out is asked for the files it names.
            foreach (var pattern in run.Files) await sources.Count(z => ( run with { Files = [pattern.TrimStart('!')] } ).Changes(z[folder.Length..])).Should().BeGreaterThan(0);
        }
    }

    /// <summary>One that was renamed would run again, for every change.</summary>
    [Test]
    public async Task Should_Leave_Out_Tests_There_Are()
    {
        foreach (var run in MutationTests.Parts.SelectMany(z => z.Runs).Where(z => z.Without is { }))
        {
            var folder = Path.GetDirectoryName(Project(run.Tests))! + "/";
            await RepositoryFiles.Tracked.Where(z => z.StartsWith(folder, StringComparison.Ordinal) && z.EndsWith(".cs", StringComparison.Ordinal))
                                 .Count(z => RepositoryFiles.Read(z).Contains($" {run.Without}(", StringComparison.Ordinal))
                                 .Should().BeEqualTo(1);
        }
    }

    [Test]
    [Arguments("Idempotency/Store.cs", true, "**/Idempotency/**/*.cs")]
    [Arguments("Store.cs", true, "**/Store.cs{10..100}")]
    [Arguments("Idempotency/Store.cs", false, "**/*.cs", "!**/Store.cs")]
    [Arguments("Idempotency/Key.cs", true, "!**/Store.cs")]
    [Arguments("Idempotency/Store.cs", false, "*.cs")]
    public async Task Should_Read_Patterns_As_Stryker_Does(string file, bool changes, params string[] patterns) =>
        await ( Run with { Files = patterns } ).Changes(file).Should().BeEqualTo(changes);

    [Test]
    public async Task Should_Name_Templates_There_Are() =>
        await MutationTests.Parts.SelectMany(z => z.Templates)
                           .Where(z => !RepositoryFiles.Tracked.Any(file => file.EndsWith($"/{z}.cs.template", StringComparison.Ordinal)))
                           .Should().BeEmpty();

    [Test]
    public async Task Should_Have_A_Job_For_Each_Part()
    {
        var parts = JobParts().Match(RepositoryFiles.Read(".github/workflows/mutation.yml")).Groups[1].Value.Split(", ");
        await parts.Should().BeEquivalentTo(MutationTests.Parts.Select(z => z.Name));
    }

    [Test]
    public async Task Should_Count_What_The_Report_Says()
    {
        var result = Read(("Killed", 3), ("Timeout", 4), ("Survived", 9), ("NoCoverage", 7), ("CompileError", 1), ("Ignored", 2), ("RuntimeError", 5), ("Pending", 6));

        await result.Noticed.Should().BeEqualTo(2);
        await result.Tested.Should().BeEqualTo(3);
        await result.Score.Should().BeEqualTo(50);
        await result.Survivors.Should().BeEquivalentTo(
            [
                new Survivor("Idempotency/Store.cs", 7, "Statement mutation", ";", false),
                new Survivor("Idempotency/Store.cs", 9, "Statement mutation", ";", true),
            ]
        );
        await result.NotCompiled["Idempotency/Store.cs"].Should().BeEqualTo(1);
        await result.Broken.Should().BeEqualTo(2);
        await result.Failure.Should().BeNull();
    }

    /// <summary>Stryker's report has files outside the patterns, with changes that didn't compile.</summary>
    [Test]
    public async Task Should_Leave_Out_The_Files_The_Run_Does_Not_Change()
    {
        var result = Read(Run with { Files = ["**/Validation/**/*.cs"] }, ("Killed", 3), ("Survived", 9), ("CompileError", 1));
        await result.Tested.Should().BeEqualTo(0);
        await result.NotCompiled.Should().BeEmpty();
    }

    /// <summary>Such a run says nothing about the tests, so it fails.</summary>
    [Test]
    [Arguments("NoCoverage")]
    [Arguments("CompileError")]
    [Arguments("Ignored")]
    public async Task Should_Have_Tested_Nothing_When_No_Test_Ran_A_Change(string status)
    {
        var result = Read((status, 1));
        await result.Failure.Should().StartWith("No test ran a changed line of Rocket.Surgery.LaunchPad.Foundation");
        await result.Score.Should().BeEqualTo(0);
    }

    /// <summary>A test runner that hangs or crashes with every change would have the best score there is.</summary>
    [Test]
    public async Task Should_Not_Trust_Tests_That_Do_Not_Work()
    {
        await Read(("Timeout", 1), ("Timeout", 2), ("NoCoverage", 3)).Failure.Should().StartWith("No test of");
        await Read(("Killed", 1), ("RuntimeError", 2), ("RuntimeError", 3)).Failure.Should().Contain("crashed with 2 changes, and came to an end with 1 only");
    }

    [Test]
    public async Task Should_Not_Fail_For_A_Low_Score() => await Read(("Survived", 1), ("Survived", 2), ("NoCoverage", 3)).Failure.Should().BeNull();

    [Test]
    public async Task Should_Summarize_A_Part()
    {
        var summary = MutationTests.Summarize(Part, [Read(("Killed", 3), ("Survived", 9), ("Survived", 12), ("CompileError", 1))], [], 1);

        await summary.Should().Contain("| Rocket.Surgery.LaunchPad.Foundation | Idempotency.Tests | 33.3 % | 1 | 2 | 0 | 1 | 0 |");
        await summary.Should().Contain("- Idempotency/Store.cs:9 Statement mutation: `` ; ``");
        await summary.Should().Contain("- and 1 more, which the HTML report has");
        await summary.Should().Contain("- `LaunchPadIdempotencyBehavior`: a template");
        await summary.Should().Contain("- What a generator writes.");
        await summary.Should().Contain("- 1 changes in Idempotency/Store.cs, with which the code doesn't compile.");
    }

    /// <summary>Two runs can change one project with different tests, and the first can have more to say than fits.</summary>
    [Test]
    public async Task Should_List_What_Each_Run_Found()
    {
        var summary = MutationTests.Summarize(Part, [Read(("Survived", 9), ("Survived", 12)), Read(Run with { Tests = "OpenApi.Tests" }, ("Survived", 20))], [], 1);

        await summary.Should().Contain("<summary>Rocket.Surgery.LaunchPad.Foundation with Idempotency.Tests: 2 changes that no test noticed</summary>");
        await summary.Should().Contain("<summary>Rocket.Surgery.LaunchPad.Foundation with OpenApi.Tests: 1 changes that no test noticed</summary>");
        await summary.Should().Contain("- Idempotency/Store.cs:20 Statement mutation");
    }

    [Test]
    public async Task Should_Name_Both_Test_Projects_Of_A_Run()
    {
        var summary = MutationTests.Summarize(Part, [Read(Run with { MoreTests = "Validation.Tests" }, ("Killed", 3), ("Survived", 9))], []);

        await summary.Should().Contain("| Rocket.Surgery.LaunchPad.Foundation | Idempotency.Tests, Validation.Tests | 50.0 % |");
        await summary.Should().Contain("<summary>Rocket.Surgery.LaunchPad.Foundation with Idempotency.Tests and Validation.Tests: 1 changes that no test noticed</summary>");
    }

    [Test]
    public async Task Should_Say_Why_A_Run_Failed() =>
        await MutationTests.Summarize(Part, [], ["Stryker ended with 1."]).Should().Contain("**Failed:** Stryker ended with 1.");

    private static MutationResult Read(params (string Status, int Line)[] mutants) => Read(Run, mutants);

    private static MutationResult Read(MutationRun run, params (string Status, int Line)[] mutants)
    {
        var list = string.Join(",", mutants.Select((z, index) => $$"""{ "id": "{{index}}", "mutatorName": "Statement mutation", "replacement": ";", "status": "{{z.Status}}", "location": { "start": { "line": {{z.Line}}, "column": 1 }, "end": { "line": {{z.Line}}, "column": 2 } } }"""));
        return MutationTests.Read(run, $$"""{ "schemaVersion": "2", "files": { "/launchpad/Foundation/Idempotency/Store.cs": { "language": "cs", "source": "", "mutants": [{{list}}] } } }""", "/launchpad/Foundation");
    }

    private static string Project(string name) => RepositoryFiles.SolutionProjects.Single(z => Path.GetFileNameWithoutExtension(z) == name);

    [GeneratedRegex(@"^ *part: \[(.*)\]$", RegexOptions.Multiline)]
    private static partial Regex JobParts();
}
