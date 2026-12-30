using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Build;

/// <summary>The least coverage of an assembly, in whole percent.</summary>
/// <param name="Lines">Of its lines.</param>
/// <param name="Branches">Of its branch outcomes.</param>
public sealed record CoverageFloor(int Lines, int Branches);

/// <summary>What the tests cover of an assembly.</summary>
/// <param name="Assembly">The assembly's name.</param>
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

/// <summary>Something that is wrong with a floor.</summary>
/// <param name="Text">What it is.</param>
/// <param name="IsOutOfDate">
///     The floor only has to be raised. Two pull requests that each cover a little more can bring that about together, so it is for the next one
///     to say, and not for main.
/// </param>
public sealed record FloorProblem(string Text, bool IsOutOfDate = false);

/// <summary>
///     The floors of <c>build/coverage-floors.json</c> and the coverage they are compared with (<c>CONTRIBUTING.md</c> says how one is changed).
///     Both go by the name of the assembly, so a project that moves to another folder keeps its floor. It uses nothing of the pipeline, so
///     <c>foundation/test/Repository.Tests</c> compiles it too.
/// </summary>
public static partial class CoverageFloors
{
    /// <summary>A floor this many percent below the one an assembly would get now has to be raised.</summary>
    public const int Slack = 2;

    /// <summary>Reads the floors.</summary>
    /// <param name="json">The text of the file.</param>
    public static IReadOnlyDictionary<string, CoverageFloor> Read(string json) =>
        JsonSerializer.Deserialize(json, CoverageFloorsJson.Default.DictionaryStringCoverageFloor) ?? throw new InvalidOperationException("The coverage floors are empty.");

    /// <summary>Writes the floors, sorted by assembly.</summary>
    /// <param name="floors">The floors.</param>
    public static string Write(IReadOnlyDictionary<string, CoverageFloor> floors) =>
        JsonSerializer.Serialize(new(floors.ToDictionary(), StringComparer.Ordinal), CoverageFloorsJson.Default.SortedDictionaryStringCoverageFloor) + "\n";

    /// <summary>
    ///     Reads the coverage of each assembly from a Cobertura report. A line counts once, however many classes the compiler made of the
    ///     method it is in.
    /// </summary>
    /// <param name="cobertura">The report.</param>
    public static IReadOnlyList<AssemblyCoverage> Measure(XDocument cobertura) =>
    [
        .. cobertura.Descendants("package")
                    .GroupBy(static package => package.Attribute("name")!.Value, StringComparer.Ordinal)
                    .Select(static packages => Measure(packages.Key, packages.Descendants("class")))
                    .OrderBy(static coverage => coverage.Assembly, StringComparer.Ordinal),
    ];

    private static AssemblyCoverage Measure(string assembly, IEnumerable<XElement> classes)
    {
        var lines = classes.SelectMany(static type => type.Descendants("line").Select(line => (File: type.Attribute("filename")!.Value, Line: line)))
                           .GroupBy(static line => (line.File, line.Line.Attribute("number")!.Value))
                           .Select(
                                static same =>
                                {
                                    var outcomes = same.Select(static line => Outcomes(line.Line)).ToArray();
                                    return (
                                        IsCovered: same.Any(static line => line.Line.Attribute("hits")!.Value != "0"),
                                        Covered: outcomes.Max(static outcome => outcome.Covered),
                                        All: outcomes.Max(static outcome => outcome.All)
                                    );
                                }
                            )
                           .ToArray();
        return new(assembly, lines.Count(static line => line.IsCovered), lines.Length, lines.Sum(static line => line.Covered), lines.Sum(static line => line.All));
    }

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
    /// <param name="packages">The packages there are, which all have to be in the report.</param>
    public static IEnumerable<FloorProblem> Problems(
        IReadOnlyDictionary<string, CoverageFloor> floors,
        IReadOnlyCollection<AssemblyCoverage> measured,
        IReadOnlyCollection<string> packages
    )
    {
        foreach (var coverage in measured)
        {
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
            yield return new($"{package} isn't in the coverage report: no test project references it.");
        foreach (var assembly in floors.Keys.Where(assembly => !reported.Contains(assembly)).Except(packages, StringComparer.Ordinal).Order(StringComparer.Ordinal))
            yield return new($"{assembly} has a floor and is no package. Rename the floor with its project, or remove it.");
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
        var table = new StringBuilder("| Assembly | Lines | Floor | Branches | Floor |\n| --- | ---: | ---: | ---: | ---: |\n");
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
