using System.Collections.Immutable;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using ModularPipelines;
using ModularPipelines.Context;
using Rocket.Surgery.ModularPipelines.Extensions;
using Rocket.Surgery.ModularPipelines.Extensions.Modules;

namespace Build;

/// <summary>
///     Compares the coverage of each package and each measured template with its floor (<c>build/coverage-floors.json</c>), and fails on CI when one is below it or has none,
///     and in a pull request also when one is out of date. On a dev machine it only says so, as a run there can leave out the tests that need Docker.
/// </summary>
[DependsOn<GenerateCodeCoverageReportsModule>]
public sealed class CoverageFloorsModule(SharedSettings sharedSettings, TestSettings testSettings) : Module<ImmutableList<AssemblyCoverage>>
{
    protected override async Task<ImmutableList<AssemblyCoverage>> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var isCI = Environment.GetEnvironmentVariable("CI") is "true" or "1";
        var report = testSettings.CoverageDirectory.GetFile("test.cobertura.xml");
        if (!report.Exists)
        {
            if (isCI && testSettings.IsEnabled) throw new InvalidOperationException($"The tests left no coverage report ({report.Path}).");
            return [];
        }

        var floorsFile = Path.Combine(sharedSettings.RootDirectory.Path, "build", "coverage-floors.json");
        var floors = CoverageFloors.Read(await File.ReadAllTextAsync(floorsFile, cancellationToken));
        // The report of all suites has the packages only (.netconfig), or it would list a template again for each project it is written into.
        var suites = ( await context.GetModule<GenerateCodeCoverageReportsModule>() ).ValueOrDefault?.InputReports ?? [];
        var templateLines = CoverageFloors.TemplateLines(suites.Select(static suite => XDocument.Load(suite.Path)));
        var measured = CoverageFloors.Measure([.. CoverageFloors.PackageLines(XDocument.Load(report.Path)), .. templateLines]).ToImmutableList();

        var table = $"{CoverageFloors.Table(floors, measured)}\nLines of the templates that no test runs:\n\n{CoverageFloors.NotRun(templateLines)}";
        CoverageLog.LogCoverage(context.Logger, table);
        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
            await File.AppendAllTextAsync(summary, $"### Coverage\n\n{table}\n", cancellationToken);

        var packages = CoverageFloors.Packages(XDocument.Load(Path.Combine(sharedSettings.RootDirectory.Path, "LaunchPad.slnx")));
        var templates = CoverageFloors.Templates(XDocument.Load(Path.Combine(sharedSettings.RootDirectory.Path, "eng", "MeasuredTemplates.targets")));
        var problems = CoverageFloors.Problems(floors, measured, [.. packages, .. templates]).ToArray();
        if (problems is []) return measured;

        // In the coverage artifact, to copy over the one in the repository.
        var raised = CoverageFloors.Write(CoverageFloors.Raise(floors, measured));
        await File.WriteAllTextAsync(testSettings.CoverageDirectory.GetFile("coverage-floors.json").Path, raised, cancellationToken);
        var message = $"{string.Join('\n', problems.Select(static problem => problem.Text))}\n\nAdd a test for what is no longer covered. Where a floor is missing or out of date, build/coverage-floors.json becomes:\n{raised}";
        // A floor that only has to be raised stops the pull request, where that can be done, and neither main nor the merge queue.
        var isPullRequest = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME") is "pull_request";
        if (isCI && ( isPullRequest || problems.Any(static problem => !problem.IsOutOfDate) )) throw new InvalidOperationException(message);
        CoverageLog.LogProblems(context.Logger, message);
        return measured;
    }
}

internal static partial class CoverageLog
{
    [LoggerMessage(LogLevel.Information, "Coverage of each package and template:\n{Table}")]
    public static partial void LogCoverage(ILogger logger, string table);

    [LoggerMessage(LogLevel.Warning, "{Problems}")]
    public static partial void LogProblems(ILogger logger, string problems);
}
