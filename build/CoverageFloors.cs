using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Build;

/// <summary>The least coverage of an assembly or a template, in whole percent.</summary>
/// <param name="Lines">Of its lines.</param>
/// <param name="Branches">Of its branch outcomes.</param>
public sealed record CoverageFloor(int Lines, int Branches);

/// <summary>What the tests cover of an assembly, or of a template that is written into applications.</summary>
/// <param name="Assembly">The name of the assembly or the template.</param>
/// <param name="CoveredLines">The lines that ran.</param>
/// <param name="Lines">The lines there are.</param>
/// <param name="CoveredBranches">The branch outcomes that happened.</param>
/// <param name="Branches">The branch outcomes there are.</param>
public sealed record AssemblyCoverage(string Assembly, int CoveredLines, int Lines, int CoveredBranches, int Branches)
{
    public double LinePercent => Percent(CoveredLines, Lines);
    public double BranchPercent => Percent(CoveredBranches, Branches);

    /// <summary>
    ///     The floor this coverage would have. It leaves room for half a percent, and for at least two lines or branches, as what depends on timing
    ///     differs a little between runs. In a small assembly one line is several percent.
    /// </summary>
    public CoverageFloor Floor => WithRoomFor(1);

    /// <summary>What a floor is compared with to see whether it is out of date: a run that covers more by chance alone doesn't make it so.</summary>
    public CoverageFloor LeastFloor => WithRoomFor(2);

    private static double Percent(int covered, int all) => all == 0 ? 100 : 100d * covered / all;
    private CoverageFloor WithRoomFor(int times) => new(FloorOf(CoveredLines, Lines, times), FloorOf(CoveredBranches, Branches, times));

    // Nothing is no reason to ask for anything.
    private static int FloorOf(int covered, int all, int times) =>
        all == 0 ? 0 : Math.Max(0, (int)Math.Floor(100d * ( covered - times * Math.Max(2, all * 0.005) ) / all));
}

/// <summary>A line that can run.</summary>
/// <param name="Name">The name of the package or the template it is in.</param>
/// <param name="File">Its file.</param>
/// <param name="Number">Its number.</param>
/// <param name="IsCovered">Whether it ran.</param>
/// <param name="CoveredBranches">The branch outcomes that happened.</param>
/// <param name="Branches">The branch outcomes there are.</param>
public sealed record CoverageLine(string Name, string File, int Number, bool IsCovered, int CoveredBranches, int Branches);

/// <summary>Something that is wrong with a floor.</summary>
/// <param name="Text">What it is.</param>
/// <param name="IsOutOfDate">
///     The floor only has to be raised. Two pull requests that each cover a little more can bring that about together, so it is for the next one
///     to say, and not for main.
/// </param>
public sealed record FloorProblem(string Text, bool IsOutOfDate = false);

/// <summary>
///     The floors of <c>build/coverage-floors.json</c> and the coverage they are compared with (<c>CONTRIBUTING.md</c> says how one is changed).
///     Both go by the name of the assembly or the template, so one that moves to another folder keeps its floor. It uses nothing of the pipeline, so
///     <c>foundation/test/Repository.Tests</c> compiles it too.
/// </summary>
public static partial class CoverageFloors
{
    /// <summary>A floor this many percent below the one an assembly would get now has to be raised.</summary>
    public const int Slack = 2;

    private const string TemplateExtension = ".cs.template";

    /// <summary>Reads the floors.</summary>
    /// <param name="json">The text of the file.</param>
    public static IReadOnlyDictionary<string, CoverageFloor> Read(string json) =>
        JsonSerializer.Deserialize(json, CoverageFloorsJson.Default.DictionaryStringCoverageFloor) ?? throw new InvalidOperationException("The coverage floors are empty.");

    /// <summary>Writes the floors, sorted by assembly.</summary>
    /// <param name="floors">The floors.</param>
    public static string Write(IReadOnlyDictionary<string, CoverageFloor> floors) =>
        JsonSerializer.Serialize(new(floors.ToDictionary(), StringComparer.Ordinal), CoverageFloorsJson.Default.SortedDictionaryStringCoverageFloor) + "\n";

    /// <summary>Reads the lines of the packages. What a test or a sample has is left out.</summary>
    /// <param name="report">A Cobertura report.</param>
    public static IReadOnlyList<CoverageLine> PackageLines(XDocument report) => Lines([report], static (assembly, file) => TemplateName(file) is null && assembly.StartsWith("Rocket.Surgery.LaunchPad.", StringComparison.Ordinal) ? assembly : null);

    /// <summary>Reads the lines of the templates. One that is written into several projects has the lines that run in any of them.</summary>
    /// <param name="reports">The Cobertura reports, of which one at a time is kept in memory.</param>
    public static IReadOnlyList<CoverageLine> TemplateLines(IEnumerable<XDocument> reports) => Lines(reports, static (_, file) => TemplateName(file));

    /// <summary>Adds up the lines of each package or template.</summary>
    /// <param name="lines">The lines.</param>
    public static IReadOnlyList<AssemblyCoverage> Measure(IEnumerable<CoverageLine> lines) =>
    [
        .. lines.GroupBy(static line => line.Name, StringComparer.Ordinal)
                .Select(static all => new AssemblyCoverage(all.Key, all.Count(static line => line.IsCovered), all.Count(), all.Sum(static line => line.CoveredBranches), all.Sum(static line => line.Branches)))
                .OrderBy(static coverage => coverage.Assembly, StringComparer.Ordinal),
    ];

    /// <summary>A Markdown list of the lines no test runs, and of those with a branch no test takes. The published report has it for the packages only.</summary>
    /// <param name="lines">The lines.</param>
    public static string NotRun(IEnumerable<CoverageLine> lines)
    {
        var list = new StringBuilder();
        foreach (var all in lines.GroupBy(static line => line.Name, StringComparer.Ordinal).OrderBy(static all => all.Key, StringComparer.Ordinal))
        {
            string[] parts =
            [
                .. Text("not run", all.Where(static line => !line.IsCovered)),
                .. Text("not every branch", all.Where(static line => line.IsCovered && line.CoveredBranches < line.Branches)),
            ];
            if (parts is not []) list.Append(CultureInfo.InvariantCulture, $"- {all.Key}: {string.Join("; ", parts)}\n");
        }

        return list.ToString();

        static IEnumerable<string> Text(string what, IEnumerable<CoverageLine> lines) =>
            lines.Select(static line => line.Number).Distinct().Order().ToArray() is { Length: > 0 } numbers ? [$"{what} {string.Join(", ", numbers)}"] : [];
    }

    // A line counts once, however many classes the compiler made of the method it is in.
    private static IReadOnlyList<CoverageLine> Lines(IEnumerable<XDocument> reports, Func<string, string, string?> nameOf) =>
    [
        .. reports.SelectMany(report => Read(report, nameOf))
                  .GroupBy(static line => (line.Name, line.File, line.Number))
                  .Select(static same => same.Aggregate(static (one, other) => one with
                       {
                           IsCovered = one.IsCovered || other.IsCovered,
                           CoveredBranches = Math.Max(one.CoveredBranches, other.CoveredBranches),
                           Branches = Math.Max(one.Branches, other.Branches),
                       })),
    ];

    private static CoverageLine[] Read(XDocument report, Func<string, string, string?> nameOf) =>
    [
        .. from package in report.Descendants("package")
           from type in package.Descendants("class")
           let file = type.Attribute("filename")!.Value
           let name = nameOf(package.Attribute("name")!.Value, file)
           where name is { }
           from line in type.Descendants("line")
           let outcomes = Outcomes(line)
           select new CoverageLine(
               name,
               file,
               int.Parse(line.Attribute("number")!.Value, CultureInfo.InvariantCulture),
               line.Attribute("hits")!.Value != "0",
               outcomes.Covered,
               outcomes.All
           ),
    ];

    private static string? TemplateName(string file) =>
        file.EndsWith(TemplateExtension, StringComparison.Ordinal) ? file[( file.LastIndexOfAny(['/', '\\']) + 1 )..^TemplateExtension.Length] : null;

    private static (int Covered, int All) Outcomes(XElement line) =>
        ConditionCoverage().Match(line.Attribute("condition-coverage")?.Value ?? "") is { Success: true } match
            ? (int.Parse(match.Groups[1].ValueSpan, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].ValueSpan, CultureInfo.InvariantCulture))
            : (0, 0);

    /// <summary>The packages of the solution that have code: the SDKs are MSBuild files alone. A project is named after its assembly.</summary>
    /// <param name="solution">The solution (<c>.slnx</c>).</param>
    public static IReadOnlyList<string> Packages(XDocument solution) =>
    [
        .. solution.Descendants("Project")
                   .Select(static project => Path.GetFileNameWithoutExtension(project.Attribute("Path")!.Value))
                   .Where(static name => name.StartsWith("Rocket.Surgery.LaunchPad.", StringComparison.Ordinal)
                       && !$"{name}.".StartsWith("Rocket.Surgery.LaunchPad.Sdk.", StringComparison.Ordinal)),
    ];

    /// <summary>The templates that are measured, by name (<c>eng/MeasuredTemplates.targets</c>).</summary>
    /// <param name="targets">The file that lists them.</param>
    public static IReadOnlyList<string> Templates(XDocument targets) =>
        [.. targets.Descendants("LaunchPadMeasuredTemplate").Select(static template => template.Attribute("Include")!.Value)];

    /// <summary>Raises each floor to what is covered now, and gives a new assembly one. None is lowered or removed.</summary>
    /// <param name="floors">The floors.</param>
    /// <param name="measured">The coverage.</param>
    public static IReadOnlyDictionary<string, CoverageFloor> Raise(IReadOnlyDictionary<string, CoverageFloor> floors, IEnumerable<AssemblyCoverage> measured)
    {
        var raised = floors.ToDictionary(StringComparer.Ordinal);
        foreach (var coverage in measured)
        {
            var floor = raised.GetValueOrDefault(coverage.Assembly, new(0, 0));
            raised[coverage.Assembly] = new(Math.Max(floor.Lines, coverage.Floor.Lines), Math.Max(floor.Branches, coverage.Floor.Branches));
        }

        return raised;
    }

    /// <summary>What is wrong: nothing when every assembly has a floor that fits what is covered.</summary>
    /// <param name="floors">The floors.</param>
    /// <param name="measured">The coverage.</param>
    /// <param name="packages">The packages and measured templates there are, which all have to be in the report.</param>
    public static IEnumerable<FloorProblem> Problems(
        IReadOnlyDictionary<string, CoverageFloor> floors,
        IReadOnlyCollection<AssemblyCoverage> measured,
        IReadOnlyCollection<string> packages
    )
    {
        foreach (var coverage in measured)
        {
            // Its floor would be zero, which nothing can be below.
            if (coverage is { CoveredLines: 0, Lines: > 0 })
            {
                yield return new($"No test runs a line of {coverage.Assembly}.");
                continue;
            }

            if (!floors.TryGetValue(coverage.Assembly, out var floor))
            {
                yield return new($"{coverage.Assembly} has no floor. {Text(coverage.LinePercent)}% of its lines and {Text(coverage.BranchPercent)}% of its branches are covered.");
                continue;
            }

            if (Compare(coverage.Assembly, "lines", coverage.LinePercent, floor.Lines, coverage.LeastFloor.Lines, coverage.Floor.Lines) is { } lines) yield return lines;
            if (Compare(coverage.Assembly, "branches", coverage.BranchPercent, floor.Branches, coverage.LeastFloor.Branches, coverage.Floor.Branches) is { } branches) yield return branches;
        }

        var reported = measured.Select(static coverage => coverage.Assembly).ToHashSet(StringComparer.Ordinal);
        foreach (var package in packages.Where(package => !reported.Contains(package)).Order(StringComparer.Ordinal))
            yield return new($"{package} isn't in the coverage report: no test loads it, or no test project has the template.");
        foreach (var assembly in floors.Keys.Where(assembly => !reported.Contains(assembly)).Except(packages, StringComparer.Ordinal).Order(StringComparer.Ordinal))
            yield return new($"{assembly} has a floor and is no package or measured template. Rename the floor with it, or remove it.");
    }

    private static FloorProblem? Compare(string assembly, string what, double percent, int floor, int least, int possible) =>
        percent < floor ? new($"{assembly} is below its floor: {Text(percent)}% of its {what} are covered, and the floor is {floor}%.")
        : least - floor >= Slack ? new($"The floor of {assembly} is out of date: {Text(percent)}% of its {what} are covered, so raise it from {floor}% to {possible}%.", true)
        : null;

    /// <summary>A Markdown table of the coverage and the floors.</summary>
    /// <param name="floors">The floors.</param>
    /// <param name="measured">The coverage.</param>
    public static string Table(IReadOnlyDictionary<string, CoverageFloor> floors, IEnumerable<AssemblyCoverage> measured)
    {
        var table = new StringBuilder("| Assembly or template | Lines | Floor | Branches | Floor |\n| --- | ---: | ---: | ---: | ---: |\n");
        foreach (var coverage in measured)
        {
            var floor = floors.GetValueOrDefault(coverage.Assembly);
            table.Append(
                CultureInfo.InvariantCulture,
                $"| {coverage.Assembly} | {Text(coverage.LinePercent)}% ({coverage.CoveredLines} of {coverage.Lines}) | {floor?.Lines.ToString(CultureInfo.InvariantCulture) ?? "-"} | {Text(coverage.BranchPercent)}% ({coverage.CoveredBranches} of {coverage.Branches}) | {floor?.Branches.ToString(CultureInfo.InvariantCulture) ?? "-"} |\n"
            );
        }

        return table.ToString();
    }

    // Rounded down, so what is below a floor doesn't look like the floor.
    private static string Text(double percent) => ( Math.Floor(percent * 10) / 10 ).ToString("0.0", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\((\d+)/(\d+)\)")]
    private static partial Regex ConditionCoverage();
}

// The pipeline is a file-based app, which has the analyzers of native AOT.
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, IndentSize = 4)]
[JsonSerializable(typeof(Dictionary<string, CoverageFloor>))]
[JsonSerializable(typeof(SortedDictionary<string, CoverageFloor>))]
internal sealed partial class CoverageFloorsJson : JsonSerializerContext;
