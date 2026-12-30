using System.Text.Json;
using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

namespace Repository.Tests.Scaffolding;

/// <summary>
///     The patterns for paths in the repository's settings. Nothing reports one that matches no file: a job is skipped, a suite runs twice or a
///     formatter rewrites a file it should leave alone.
/// </summary>
internal static partial class PathPatterns
{
    /// <summary>
    ///     The files with patterns. Every workflow is one, as each can have a filter.
    /// </summary>
    public static IEnumerable<string> Files =>
    [
        .. RepositoryFiles.Tracked.Where(z => z.StartsWith(".github/workflows/", StringComparison.Ordinal)),
        "build/appsettings.yaml",
        "biome.json",
        ".oxfmtrc.json",
        ".codacy.yml",
        ".config/hk.pkl",
    ];

    /// <summary>
    ///     Every pattern of the repository.
    /// </summary>
    public static IReadOnlyList<PathPattern> All { get; } = [.. Files.SelectMany(file => Read(file, RepositoryFiles.Read(file)))];

    /// <summary>
    ///     The patterns in a file.
    /// </summary>
    /// <param name="file">The path of the file, which says what it is.</param>
    /// <param name="text">Its text.</param>
    /// <returns>The patterns.</returns>
    public static IEnumerable<PathPattern> Read(string file, string text) =>
        file switch
        {
            "build/appsettings.yaml" => Values(Yaml(text)["testOrder"]).Select(z => new PathPattern(file, "testOrder", z, PatternUse.TestProjects, PatternSyntax.Glob)),
            "biome.json" => Json(text, "files", "includes")
                           .Where(z => z.StartsWith('!'))
                           .Select(z => new PathPattern(file, "files.includes", z, PatternUse.Exclusion, PatternSyntax.GlobOrFolder)),
            ".oxfmtrc.json" => Json(text, "ignorePatterns").Select(z => new PathPattern(file, "ignorePatterns", z, PatternUse.Exclusion, PatternSyntax.GitIgnore)),
            ".codacy.yml" => Mappings(Yaml(text))
                            .SelectMany(z => z.Children)
                            .Where(z => z.Key is YamlScalarNode { Value: "exclude_paths" })
                            .SelectMany(z => Values(z.Value))
                            .Select(z => new PathPattern(file, "exclude_paths", z, PatternUse.Exclusion, PatternSyntax.Java)),
            ".config/hk.pkl" => HkExcludes()
                               .Matches(text)
                               .SelectMany(z => PklString().Matches(z.Value))
                               .Select(z => new PathPattern(file, "exclude", z.Groups[1].Value, PatternUse.Exclusion, PatternSyntax.Glob)),
            _ => Workflow(file, Yaml(text)),
        };

    /// <summary>
    ///     Whether the patterns of a filter count a changed file, as dorny/paths-filter does with the quantifier some-with-excludes.
    /// </summary>
    /// <param name="filter">The patterns.</param>
    /// <param name="path">The path of the file.</param>
    /// <returns><see langword="true" /> if the job runs for it.</returns>
    public static bool Counts(IReadOnlyCollection<PathPattern> filter, string path) =>
        filter.Any(z => !z.Negated && z.Matches(path)) && !filter.Any(z => z.Negated && z.Matches(path));

    private static IEnumerable<PathPattern> Workflow(string file, YamlMappingNode workflow)
    {
        // on: { push: { paths: [...] } }
        if (workflow.Children.TryGetValue("on", out var on) && on is YamlMappingNode events)
        {
            foreach (var (name, value) in events)
            {
                if (value is not YamlMappingNode settings) continue;
                foreach (var key in new[] { "paths", "paths-ignore" })
                {
                    if (!settings.Children.TryGetValue(key, out var paths)) continue;
                    foreach (var path in Values(paths)) yield return new(file, $"on.{name}.{key}", path, PatternUse.PathFilter, PatternSyntax.Glob);
                }
            }
        }

        foreach (var mapping in Mappings(workflow))
        {
            // The filters of the action are YAML in a string.
            if (mapping.Children.TryGetValue("uses", out var uses) && $"{uses}".StartsWith("dorny/paths-filter@", StringComparison.Ordinal))
            {
                var with = (YamlMappingNode)mapping["with"];
                var filters = Yaml($"{with["filters"]}");
                if (filters.SelectMany(z => Values(z.Value)).Any(z => z.StartsWith('!'))
                 && !( with.Children.TryGetValue("predicate-quantifier", out var quantifier) && $"{quantifier}" == "some-with-excludes" ))
                {
                    throw new InvalidOperationException($"{file} has a filter with a pattern that starts with !, which matches everything else unless predicate-quantifier is some-with-excludes");
                }

                foreach (var (name, patterns) in filters)
                {
                    foreach (var pattern in Values(patterns)) yield return new(file, $"{name}", pattern, PatternUse.PathFilter, PatternSyntax.Glob);
                }
            }

            foreach (var (key, value) in mapping)
            {
                if ($"{key}".StartsWith("ExcludeTests__", StringComparison.Ordinal)) yield return new(file, $"{key}", $"{value}", PatternUse.TestProjects, PatternSyntax.Glob);
            }
        }
    }

    /// <summary>
    ///     The root of a YAML file.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The mapping.</returns>
    public static YamlMappingNode Yaml(string text)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(text));
        return (YamlMappingNode)stream.Documents[0].RootNode;
    }

    /// <summary>
    ///     A YAML mapping and all in it.
    /// </summary>
    /// <param name="node">The mapping.</param>
    /// <returns>The mappings.</returns>
    public static IEnumerable<YamlMappingNode> Mappings(YamlNode node) => node.AllNodes.OfType<YamlMappingNode>();

    private static IEnumerable<string> Values(YamlNode node) => node is YamlSequenceNode list ? list.Select(z => ( (YamlScalarNode)z ).Value!) : [( (YamlScalarNode)node ).Value!];

    private static string[] Json(string text, params ReadOnlySpan<string> path)
    {
        using var document = JsonDocument.Parse(text);
        var element = document.RootElement;
        foreach (var name in path) element = element.GetProperty(name);
        return [.. element.EnumerateArray().Select(z => z.GetString()!)];
    }

    // exclude = List("a", "b") of a step, and the list the whole configuration excludes.
    [GeneratedRegex("""(?:local excludes|\bexclude) =\s*List\([^)]*\)""")]
    private static partial Regex HkExcludes();

    [GeneratedRegex(""" "([^"]*)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex PklString();
}
