using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Build;

/// <summary>One run of Stryker: a project whose code it changes, and the tests that should notice.</summary>
/// <param name="Project">The name of the project, without its extension.</param>
/// <param name="Files">The files that are changed, as patterns below the project's folder.</param>
/// <param name="Tests">The name of the test project.</param>
/// <param name="Database">The one database its tests run on, where they run on several.</param>
/// <param name="Without">A test that doesn't run, by the name of its method.</param>
/// <param name="MoreTests">The name of a second test project. A change is noticed when a test of either fails.</param>
public sealed record MutationRun(string Project, IReadOnlyList<string> Files, string Tests, string? Database = null, string? Without = null, string? MoreTests = null)
{
    /// <summary>The names of its test projects.</summary>
    public IReadOnlyList<string> TestProjects => MoreTests is { } more ? [Tests, more] : [Tests];

    /// <summary>Whether the run changes a file, a path below the project's folder with <c>/</c> in it.</summary>
    /// <remarks>As Stryker reads the patterns: one that begins with <c>!</c> leaves files out, and <c>{10..100}</c> after one is a part of the file.</remarks>
    public bool Changes(string path)
    {
        var without = Files.ToLookup(z => z.StartsWith('!'), z => Regex.Replace(z.TrimStart('!'), @"(\{\d+\.\.\d+\})+$", ""));
        return ( !without[false].Any() || Matches(without[false], path) ) && !Matches(without[true], path);
    }

    /// <summary>What a message calls the run: several of a part may change one project.</summary>
    public override string ToString() => $"{Project} with {string.Join(" and ", TestProjects)}";

    private static bool Matches(IEnumerable<string> patterns, string path) =>
        patterns.Any(z => Regex.IsMatch(path, $"^{Regex.Escape(z).Replace(@"\*\*/", "(.*/)?", StringComparison.Ordinal).Replace(@"\*", "[^/]*", StringComparison.Ordinal)}$", RegexOptions.CultureInvariant));
}

/// <summary>A part of LaunchPad that is tested with mutations.</summary>
/// <param name="Name">What <c>mise run test:mutation</c> takes.</param>
/// <param name="Runs">The runs it takes.</param>
/// <param name="Templates">The templates that belong to it. Stryker can't change them, as an application compiles them and not the package.</param>
/// <param name="LeftOut">What else its report can't say anything about.</param>
public sealed record MutationPart(string Name, IReadOnlyList<MutationRun> Runs, IReadOnlyList<string> Templates, IReadOnlyList<string> LeftOut);

/// <summary>A change that no test noticed.</summary>
/// <param name="File">The changed file, below the project's folder.</param>
/// <param name="Line">Its line.</param>
/// <param name="Mutator">The kind of change.</param>
/// <param name="Replacement">What the code was changed to.</param>
/// <param name="Covered">Whether a test ran the code at all.</param>
public sealed record Survivor(string File, int Line, string Mutator, string Replacement, bool Covered);

/// <summary>What a run found.</summary>
/// <param name="Run">The run.</param>
/// <param name="Noticed">The changes that made a test fail or never end.</param>
/// <param name="Survivors">The changes that no test noticed.</param>
/// <param name="NotCompiled">How many changes were not tried, by file, as the code didn't compile with them.</param>
/// <param name="Broken">How many changes say nothing, as the tests crashed or never ran with them.</param>
/// <param name="Endless">How many of the noticed changes made a test never end.</param>
public sealed record MutationResult(MutationRun Run, int Noticed, IReadOnlyList<Survivor> Survivors, IReadOnlyDictionary<string, int> NotCompiled, int Broken = 0, int Endless = 0)
{
    /// <summary>The changes that a test had the chance to notice.</summary>
    public int Tested => Noticed + Survivors.Count(z => z.Covered);

    /// <summary>The noticed changes in percent of all that could be tried.</summary>
    public double Score => Noticed + Survivors.Count is var all and > 0 ? 100d * Noticed / all : 0;

    /// <summary>Why the result says nothing about the tests, or null. A low score is no reason.</summary>
    public string? Failure =>
        Tested == 0 ? $"No test ran a changed line of {Run}, so this says nothing about its tests."
        : Tested == Endless ? $"No test of {Run} came to an end with a change, so the tests don't work here."
        : Broken > Tested ? $"The tests of {Run} crashed with {Broken} changes, and came to an end with {Tested} only."
        : null;
}

/// <summary>The parts of LaunchPad that are tested with mutations every night, and what their reports say.</summary>
public static class MutationTests
{
    private const string OnSqlite =
        "PostgreSQL and SQL Server: the tests run on SQLite only, as each change would start the containers again. What matters only on those two shows up as a change that no test noticed or ran.";

    // Stryker never hears which lines it ran, and would run it for every change: it takes ten seconds.
    private const string Killed = "Should_Send_Every_Committed_Event_When_The_Sender_Is_Killed";
    private const string WithoutKilled = "`" + Killed + "`, which starts and kills processes of its own.";

    /// <summary>How long one run may take. The job of a part has time for all of its runs, so that it still says what the others found.</summary>
    public static TimeSpan Limit { get; } = TimeSpan.FromMinutes(110);

    /// <summary>The parts, each of which has a job of its own.</summary>
    public static IReadOnlyList<MutationPart> Parts { get; } =
    [
        new(
            "outbox",
            [
                new("Rocket.Surgery.LaunchPad.Events.Producers", ["**/*.cs"], "Events.Producers.Tests"),
                new("Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework", ["**/*.cs"], "Events.EntityFramework.Tests", "Sqlite", Killed),
            ],
            ["LaunchPadEventHostsJoint", "LaunchPadEventsInstrumentationJoint", "LaunchPadJointDbContextOptionsBuilder"],
            [OnSqlite, WithoutKilled]
        ),
        new(
            "inbox",
            [
                new("Rocket.Surgery.LaunchPad.Events.Consumers", ["**/*.cs", "!**/ReceivingInstrumentation.cs"], "Events.Consumers.Tests"),
                // What makes two deliveries the same event.
                new("Rocket.Surgery.LaunchPad.Events", ["**/Inbox*.cs"], "Events.EntityFramework.Tests", "Sqlite", Killed),
                new("Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework", ["**/*.cs"], "Events.EntityFramework.Tests", "Sqlite", Killed),
            ],
            ["LaunchPadInboxBehavior", "LaunchPadEventHostsJoint", "LaunchPadEventsInstrumentationJoint"],
            [OnSqlite, WithoutKilled, "The trace of a delivery (`ReceivingInstrumentation`), which the tests with Azure Service Bus check."]
        ),
        new(
            "event-stores",
            [new("Rocket.Surgery.LaunchPad.Events.EntityFramework", ["**/*.cs"], "Events.EntityFramework.Tests", "Sqlite", Killed)],
            [],
            [OnSqlite, WithoutKilled]
        ),
        new(
            "authorization",
            [new("Rocket.Surgery.LaunchPad.Authorization", ["**/*.cs", "!**/AccessRules.cs"], "Authorization.Tests")],
            ["LaunchPadAuthorizationRefusalsJoint"],
            [
                "The callers of ASP.NET Core and HotChocolate, which are packages of their own.",
                "How the rules of a request are read (`AccessRules`). They are read once for each type and kept, and Stryker makes one change after another in the same process, so the tests go on with the rules from before a change.",
            ]
        ),
        new(
            "validation",
            [
                new("Rocket.Surgery.LaunchPad.Foundation", ["**/Validation/**/*.cs", "!**/ValidationManifest.cs", "!**/ValidatedFields.cs"], "Validation.Tests"),
                // What only the documents and only forms use, with the tests of each too.
                new("Rocket.Surgery.LaunchPad.Foundation", ["**/Validation/ValidationManifest.cs"], "OpenApi.Tests", MoreTests: "Validation.Tests"),
                new("Rocket.Surgery.LaunchPad.Foundation", ["**/Validation/ValidatedFields.cs"], "Validation.Blazor.Tests", MoreTests: "Validation.Tests"),
            ],
            ["LaunchPadValidatorsJoint", "LaunchPadValidatorBehavior", "LaunchPadNotificationValidatorBehavior", "LaunchPadValidationResultsJoint"],
            ["The validators themselves, which a generator writes into the application."]
        ),
        new(
            "idempotency",
            [
                new("Rocket.Surgery.LaunchPad.Foundation", ["**/Idempotency/**/*.cs"], "Idempotency.Tests"),
                new("Rocket.Surgery.LaunchPad.AspNetCore", ["**/Idempotency/**/*.cs"], "Idempotency.AspNetCore.Tests"),
            ],
            ["LaunchPadIdempotencyBehavior", "LaunchPadHybridCacheIdempotencyStore", "LaunchPadIdempotentRequestsJoint"],
            ["What a generator writes for each request: its key, its hash and how its answer is stored.", "Whose key it is with access rules, which the part `authorization` has."]
        ),
    ];

    /// <summary>Reads Stryker's report, a JSON file in the format all versions of Stryker share.</summary>
    /// <param name="run">The run it is about.</param>
    /// <param name="report">Its text.</param>
    /// <param name="folder">The folder of the run's project, which the paths are made relative to.</param>
    public static MutationResult Read(MutationRun run, string report, string folder)
    {
        using var document = JsonDocument.Parse(report);
        var (noticed, endless, broken) = (0, 0, 0);
        List<Survivor> survivors = [];
        SortedDictionary<string, int> notCompiled = [with(StringComparer.Ordinal)];
        foreach (var file in document.RootElement.GetProperty("files").EnumerateObject())
        {
            var path = Path.IsPathRooted(file.Name) ? Path.GetRelativePath(folder, file.Name) : file.Name;
            path = path.Replace('\\', '/');
            // Stryker lists other files too, with the changes it made and took back.
            if (!run.Changes(path)) continue;
            foreach (var mutant in file.Value.GetProperty("mutants").EnumerateArray())
            {
                switch (mutant.GetProperty("status").GetString())
                {
                    case "Killed":
                        noticed++;
                        break;
                    case "Timeout":
                        noticed++;
                        endless++;
                        break;
                    // Stryker didn't try it, as it is in code it was told to leave alone, for example.
                    case "Ignored":
                        break;
                    case "CompileError":
                        notCompiled[path] = notCompiled.GetValueOrDefault(path) + 1;
                        break;
                    case "Survived" or "NoCoverage":
                        survivors.Add(
                            new(
                                path,
                                mutant.GetProperty("location").GetProperty("start").GetProperty("line").GetInt32(),
                                mutant.GetProperty("mutatorName").GetString()!,
                                mutant.TryGetProperty("replacement", out var replacement) ? replacement.GetString() ?? "" : "",
                                mutant.GetProperty("status").GetString() == "Survived"
                            )
                        );
                        break;
                    // The test process crashed, or a status there wasn't when this was written.
                    default:
                        broken++;
                        break;
                }
            }
        }

        return new(run, noticed, [.. survivors.OrderBy(z => z.File, StringComparer.Ordinal).ThenBy(z => z.Line)], notCompiled, broken, endless);
    }

    /// <summary>The report of a part, in Markdown.</summary>
    /// <param name="part">The part.</param>
    /// <param name="results">The runs that came to an end.</param>
    /// <param name="failures">Why the others didn't.</param>
    /// <param name="most">How many survivors it lists for each run. Stryker's own report has them all.</param>
    public static string Summarize(MutationPart part, IReadOnlyList<MutationResult> results, IReadOnlyList<string> failures, int most = 100)
    {
        var text = new StringBuilder().Append(CultureInfo.InvariantCulture, $"## Mutation tests: {part.Name}\n\n");
        foreach (var failure in failures) text.Append(CultureInfo.InvariantCulture, $"**Failed:** {failure}\n\n");
        if (results.Count > 0)
        {
            text.Append("| Package | Tests | Score | Noticed | No test noticed | No test ran it | Didn't compile | Tests crashed |\n| --- | --- | --: | --: | --: | --: | --: | --: |\n");
            foreach (var result in results)
            {
                text.Append(
                    CultureInfo.InvariantCulture,
                    $"| {result.Run.Project} | {string.Join(", ", result.Run.TestProjects)} | {result.Score:0.0} % | {result.Noticed} | {result.Survivors.Count(z => z.Covered)} | {result.Survivors.Count(z => !z.Covered)} | {result.NotCompiled.Values.Sum()} | {result.Broken} |\n"
                );
            }

            text.Append('\n');
        }

        // Each run has its own list, or those of the last ones would not be seen.
        foreach (var result in results.Where(static z => z.Survivors.Count > 0))
        {
            text.Append(CultureInfo.InvariantCulture, $"<details><summary>{result.Run}: {result.Survivors.Count} changes that no test noticed</summary>\n\n");
            foreach (var survivor in result.Survivors.Take(most))
            {
                text.Append(CultureInfo.InvariantCulture, $"- {survivor.File}:{survivor.Line} {survivor.Mutator}{( survivor.Covered ? "" : ", no test runs it" )}: {Code(survivor.Replacement)}\n");
            }

            if (result.Survivors.Count > most) text.Append(CultureInfo.InvariantCulture, $"- and {result.Survivors.Count - most} more, which the HTML report has\n");
            text.Append("\n</details>\n\n");
        }

        text.Append("### Not covered\n\n");
        foreach (var template in part.Templates) text.Append(CultureInfo.InvariantCulture, $"- `{template}`: a template, which is compiled into the application and not into the package.\n");
        foreach (var leftOut in part.LeftOut) text.Append(CultureInfo.InvariantCulture, $"- {leftOut}\n");
        foreach (var (file, count) in results.SelectMany(z => z.NotCompiled)) text.Append(CultureInfo.InvariantCulture, $"- {count} changes in {file}, with which the code doesn't compile. Stryker leaves out all changes of a method when it can't tell which one is to blame.\n");
        return text.ToString();
    }

    // On one line, and short: a removed block is as long as the block.
    private static string Code(string text)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length > 120) line = line[..117] + "...";
        return line.Length == 0 ? "removed" : $"`` {line} ``";
    }
}
