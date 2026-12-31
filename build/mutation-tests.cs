#!/usr/bin/env dotnet
#:include ./MutationTests.cs
#:property PublishAot=false
#:property AssemblyName=MutationTestRun
#:property RootNamespace=Build

// Runs Stryker.NET on one part of LaunchPad and writes its report to artifacts/mutation/{part}. MutationTests.cs has the parts.
// A low score is no failure. A run that tried no change at all is one, as is a run of Stryker that failed.
using System.Diagnostics;
using Build;

// Stryker adds one pattern to another, so one that is given takes the place of the part's own.
var files = args.Index()
                .Select(z => z.Item is "--mutate" or "-m" ? args.ElementAtOrDefault(z.Index + 1) : z.Item.Split(['=', ':'], 2) is ["--mutate" or "-m", var pattern] ? pattern : null)
                .OfType<string>()
                .ToArray();
var part = args is [var name, ..] ? MutationTests.Parts.FirstOrDefault(z => z.Name == name) : null;
if (part is null)
{
    Console.Error.WriteLine($"Usage: mise run test:mutation <part> [options of Stryker]. The parts are {string.Join(", ", MutationTests.Parts.Select(z => z.Name))}.");
    return 1;
}

var root = Environment.CurrentDirectory;
var projects = Read("git", ["ls-files", "*.csproj"]).Split('\n', StringSplitOptions.RemoveEmptyEntries).ToDictionary(z => Path.GetFileNameWithoutExtension(z), z => Path.Combine(root, z));
var output = Path.Combine(root, "artifacts", "mutation", part.Name);
if (Directory.Exists(output)) Directory.Delete(output, true);
Directory.CreateDirectory(output);
List<MutationResult> results = [];
List<string> failures = [];
foreach (var planned in part.Runs)
{
    var run = files is [] ? planned : planned with { Files = files };
    var source = Path.GetDirectoryName(projects[run.Project])!;
    // The file is in another run of the part.
    if (!Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories).Select(z => Path.GetRelativePath(source, z).Replace('\\', '/')).Any(z => run.Changes(z) && planned.Changes(z))) continue;

    var folder = Path.Combine(output, run.Project, run.Tests);
    Directory.CreateDirectory(folder);
    string[] arguments =
    [
        "--test-runner", "mtp", "--project", $"{run.Project}.csproj", "--configuration", "Release", "--output", folder, "--skip-version-check",
        "--config-file", Path.Combine(root, "build", "stryker-config.json"),
        "--reporter", "json", "--reporter", "html", "--reporter", "progress",
        .. run.MoreTests is { } ? run.TestProjects.SelectMany(z => (string[])["--test-project", projects[z]]) : [],
        .. run.Without is { } test ? (string[])["--test-case-filter", $"FullyQualifiedName!~{test}"] : [],
        .. files is [] ? run.Files.SelectMany(z => (string[])["--mutate", z]) : [],
        .. args[1..],
    ];
    // Stryker takes several test projects only where the changed project is.
    if (await Start("dotnet-stryker", arguments, run.MoreTests is { } ? source : Path.GetDirectoryName(projects[run.Tests])!, run.Database) is not { } code)
    {
        failures.Add($"{run} took longer than {MutationTests.Limit.TotalMinutes} minutes, and Stryker writes its report at the end.");
        continue;
    }

    var report = Path.Combine(folder, "reports", "mutation-report.json");
    if (code != 0 || !File.Exists(report))
    {
        failures.Add($"Stryker ended with {code} for {run}{( File.Exists(report) ? "" : " and wrote no report" )}. Its log says why.");
        continue;
    }

    var result = MutationTests.Read(run, File.ReadAllText(report), source);
    results.Add(result);
    if (result.Failure is { } failure) failures.Add(failure);
}

if (results.Count == 0 && failures.Count == 0) failures.Add("No file of the part has that name.");
var summary = MutationTests.Summarize(part, results, failures);
File.WriteAllText(Path.Combine(output, "summary.md"), summary);
if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } step) File.AppendAllText(step, summary);
Console.WriteLine(summary);
Console.WriteLine($"The reports are in {output}.");
return failures.Count == 0 ? 0 : 1;

static async Task<int?> Start(string command, IEnumerable<string> arguments, string folder, string? database)
{
    var start = new ProcessStartInfo(command, arguments) { WorkingDirectory = folder };
    // Events.EntityFramework.Tests skips the tests on any other.
    if (database is { }) start.Environment["LAUNCHPAD_TEST_DATABASE"] = database;
    using var process = Process.Start(start)!;
    using var limit = new CancellationTokenSource(MutationTests.Limit);
    try
    {
        await process.WaitForExitAsync(limit.Token);
        return process.ExitCode;
    }
    catch (OperationCanceledException)
    {
        process.Kill(entireProcessTree: true);
        return null;
    }
}

static string Read(string command, IEnumerable<string> arguments)
{
    using var process = Process.Start(new ProcessStartInfo(command, arguments) { RedirectStandardOutput = true })!;
    var text = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return text;
}
