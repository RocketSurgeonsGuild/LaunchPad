using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Builds.TestSupport;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Registry;

namespace Generators.Core.Tests;

/// <summary>
///     Every diagnostic has an entry on the docs site, a link to it and a row in the release tracking of its assembly. The entries are the
///     headings of the pages in <c>docs/src/content/docs/diagnostics</c>.
/// </summary>
public partial class DiagnosticDocsTests
{
    private const string Site = "https://rocketsurgeonsguild.github.io/LaunchPad/";
    private static readonly string Pages = Path.Combine(Repository.Root, "docs/src/content/docs");

    // The folder of each analyzer project, and its assembly.
    private static readonly (string Folder, Assembly Assembly)[] Analyzers =
    [
        ("foundation/src/Analyzers", typeof(ValidatorGenerator).Assembly),
        ("foundation/src/Primitives.Analyzers", typeof(PrimitiveRegistryGenerator).Assembly),
    ];

    private static readonly DiagnosticDescriptor[] Descriptors = [.. Analyzers.SelectMany(static z => DescriptorsOf(z.Assembly))];

    private static readonly ILookup<string, Entry> Entries =
        Directory.EnumerateFiles(Path.Combine(Pages, "diagnostics"), "*.md").SelectMany(ReadEntries).ToLookup(static z => z.Id);
    private static readonly string[] ReleaseFiles = ["AnalyzerReleases.Shipped.md", "AnalyzerReleases.Unshipped.md"];

    [Test]
    public async Task Should_Find_The_Diagnostics_Of_Both_Assemblies()
    {
        var ids = Descriptors.Select(static z => z.Id).ToArray();

        await ids.Should().Contain("LPAD0001").And.Contain("LPAD2101").And.Contain("LPAD3101").And.Contain("LPAD6014");
    }

    // One ID can have several messages, each a descriptor of its own. They are one diagnostic to whoever turns it off or reads about it.
    [Test]
    public async Task Should_Say_The_Same_In_Every_Descriptor_Of_An_Id()
    {
        var different = Descriptors.DistinctBy(static z => (z.Id, Title: z.Title.ToString(CultureInfo.InvariantCulture), z.Category, z.DefaultSeverity, z.IsEnabledByDefault, z.HelpLinkUri))
                                   .GroupBy(static z => z.Id)
                                   .Where(static z => z.Count() > 1)
                                   .Select(static z => z.Key);

        await different.Should().BeEmpty();
    }

    // A descriptor that isn't a static field is one neither this test nor Roslyn's release tracking sees.
    [Test]
    public async Task Should_Find_Every_Id_The_Source_Has()
    {
        var known = Descriptors.Select(static z => z.Id).ToHashSet();
        var ids = Analyzers.Select(static z => z.Folder).Append("foundation/src/Shared").SelectMany(Sources).SelectMany(static z => IdLiteral().Matches(File.ReadAllText(z)).Select(static m => m.Groups[1].Value));

        await ids.Distinct().Where(z => !known.Contains(z)).Should().BeEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Ids))]
    public async Task Should_Describe_A_Diagnostic(string id)
    {
        var descriptor = Descriptors.First(z => z.Id == id);

        await Entries[id].Count().Should().BeEqualTo(1).Because($"docs/src/content/docs/diagnostics needs one heading '## {id}'");
        var entry = Entries[id].Single();
        await entry.Severity.Should().BeEqualTo(descriptor.DefaultSeverity.ToString()).Because($"the entry of {id} starts with its severity: '**{descriptor.DefaultSeverity}.** What is wrong'");
        await entry.Text.Should().Contain("**To fix it:** ");
        await descriptor.HelpLinkUri.Should().BeEqualTo(entry.Url);
    }

    [Test]
    public async Task Should_Describe_No_Diagnostic_There_Is_Not()
    {
        var known = Descriptors.Select(static z => z.Id).Concat(BuildErrors().Select(static z => z.Id)).ToHashSet();

        await Entries.Select(static z => z.Key).Where(z => !known.Contains(z)).Should().BeEmpty();
    }

    // Someone who picks the next free ID looks here first.
    [Test]
    public async Task Should_Not_Use_A_Retired_Id_Again()
    {
        var retired = Id().Matches(Retired().Match(File.ReadAllText(Path.Combine(Pages, "diagnostics/index.md"))).Value).Select(static z => z.Value).ToHashSet();

        await retired.Should().Contain("LPAD0003").And.Contain("LPAD1016");
        await Descriptors.Select(static z => z.Id).Where(retired.Contains).Should().BeEmpty();
    }

    [Test]
    public async Task Should_List_The_Validation_Diagnostics_With_Their_Severity()
    {
        var rows = TableRow().Matches(File.ReadAllText(Path.Combine(Pages, "diagnostics/validation.md"))).Select(static z => $"{z.Groups[1].Value} {z.Groups[2].Value}");

        await rows.Should().BeEquivalentTo(Descriptors.Where(static z => z.Id.StartsWith("LPAD3", StringComparison.Ordinal)).Select(static z => $"{z.Id} {z.DefaultSeverity}").Distinct());
    }

    // The docs build doesn't check relative links, which these are: the site has more than one address.
    [Test]
    public async Task Should_Link_To_Headings_There_Are()
    {
        var links = Directory.EnumerateFiles(Path.Combine(Pages, "diagnostics"), "*.md")
                             .SelectMany(static file => Link().Matches(File.ReadAllText(file)).Select(z => (File: file, Path: z.Groups["path"].Value, Anchor: z.Groups["anchor"].Value)))
                             .ToArray();

        await links.Length.Should().BeGreaterThan(20);
        await links.Where(static z => !HasHeading(z.File, z.Path, z.Anchor)).Select(static z => $"{Path.GetFileName(z.File)}: {z.Path}#{z.Anchor}").Should().BeEmpty();
    }

    // What a package's targets report has no descriptor: the ID and the link are attributes of the Error or Warning.
    [Test]
    public async Task Should_Describe_What_The_Targets_Of_A_Package_Report()
    {
        var errors = BuildErrors().ToArray();

        await errors.Select(static z => z.Id).Should().Contain("LPADSDK0001").And.Contain("LPADAUTH0001");
        foreach (var (id, task, link) in errors)
        {
            await Entries[id].Count().Should().BeEqualTo(1).Because($"docs/src/content/docs/diagnostics needs one heading '## {id}'");
            var entry = Entries[id].Single();
            await entry.Severity.Should().BeEqualTo(task);
            await entry.Text.Should().Contain("**To fix it:** ");
            await link.Should().BeEqualTo(entry.Url);
        }
    }

    // The analyzer that comes with Roslyn (RS2000 to RS2008) reads the source, and passes over a descriptor it can't read. This reads the descriptors.
    [Test]
    [MethodDataSource(nameof(Folders))]
    public async Task Should_Track_Every_Diagnostic_In_The_Releases_Of_Its_Assembly(string folder)
    {
        var tracked = ReleaseFiles.SelectMany(z => ReleaseRow().Matches(File.ReadAllText(Path.Combine(Repository.Root, folder, z))))
                     .Select(static z => $"{z.Groups["id"].Value} {z.Groups["category"].Value} {z.Groups["severity"].Value}");
        var expected = DescriptorsOf(Analyzers.Single(z => z.Folder == folder).Assembly).Select(static z => $"{z.Id} {z.Category} {z.DefaultSeverity}").Distinct();

        await tracked.Order().Should().BeEquivalentTo(expected.Order());
    }

    public static IEnumerable<string> Ids() => Descriptors.Select(static z => z.Id).Distinct().Order();

    public static IEnumerable<string> Folders() => Analyzers.Select(static z => z.Folder);

    private static IEnumerable<DiagnosticDescriptor> DescriptorsOf(Assembly assembly)
    {
        const BindingFlags All = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var fields = assembly.GetTypes().SelectMany(static z => z.GetFields(All)).Where(static z => z.FieldType == typeof(DiagnosticDescriptor)).Select(static z => (DiagnosticDescriptor)z.GetValue(null)!);
        var supported = assembly.GetTypes()
                                .Where(static z => !z.IsAbstract && z.IsSubclassOf(typeof(DiagnosticAnalyzer)))
                                .SelectMany(static z => ( (DiagnosticAnalyzer)Activator.CreateInstance(z)! ).SupportedDiagnostics);
        return fields.Concat(supported).Distinct();
    }

    private static IEnumerable<string> Sources(string folder) =>
        Directory.EnumerateFiles(Path.Combine(Repository.Root, folder), "*.cs", SearchOption.AllDirectories)
                 .Where(static z => !z.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !z.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    // Those of eng/ are the repository's own and in no package.
    private static IEnumerable<(string Id, string Task, string? Link)> BuildErrors() =>
        from area in Directory.EnumerateDirectories(Repository.Root)
        let source = Path.Combine(area, "src")
        where Directory.Exists(source)
        from file in Directory.EnumerateFiles(source, "*.*", SearchOption.AllDirectories)
        where file.EndsWith(".targets", StringComparison.Ordinal) || file.EndsWith(".props", StringComparison.Ordinal)
        where !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !file.Contains("node_modules")
        from element in System.Xml.Linq.XDocument.Load(file).Descendants()
        where element.Name.LocalName is "Error" or "Warning" && element.Attribute("Code")?.Value.StartsWith("LPAD", StringComparison.Ordinal) == true
        select (element.Attribute("Code")!.Value, element.Name.LocalName, element.Attribute("HelpLink")?.Value);

    // A page is served as a folder, so a link from it starts there; the index is served as the folder it is in.
    private static bool HasHeading(string file, string path, string anchor)
    {
        var from = Path.GetFileName(file) == "index.md" ? Path.GetDirectoryName(file)! : Path.ChangeExtension(file, null);
        var target = path.Length == 0 ? file : Path.GetFullPath(Path.Combine(from, path)).TrimEnd(Path.DirectorySeparatorChar) + ".md";
        return File.Exists(target)
         && ( anchor.Length == 0 || AnyHeading().Matches(File.ReadAllText(target)).Any(z => NoSlug().Replace(z.Groups[1].Value.ToLowerInvariant(), "").Replace(' ', '-') == anchor) );
    }

    private static IEnumerable<Entry> ReadEntries(string file)
    {
        var page = Path.GetFileNameWithoutExtension(file);
        return Heading().Split(File.ReadAllText(file)).Skip(1).Chunk(2).Select(z => new Entry(z[0], Severity().Match(z[1]).Groups[1].Value, z[1], $"{Site}diagnostics/{page}/#{z[0].ToLowerInvariant()}"));
    }

    [GeneratedRegex(@"^## (LPAD\w+)$", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"\A\s*\*\*(\w+)\.\*\* ")]
    private static partial Regex Severity();

    [GeneratedRegex(@"\]\((?<path>[^):#]*)(#(?<anchor>[^)]*))?\)")]
    private static partial Regex Link();

    [GeneratedRegex("^#+ (.+)$", RegexOptions.Multiline)]
    private static partial Regex AnyHeading();

    [GeneratedRegex(@"[^\w\- ]")]
    private static partial Regex NoSlug();

    [GeneratedRegex("LPAD[0-9]+")]
    private static partial Regex Id();

    [GeneratedRegex(@"^(LPAD\d+(,| and)\s)+.*?are retired", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Retired();

    [GeneratedRegex(@"^\| \[(LPAD\d+)\]\(#\w+\)\s*\| (\w+)", RegexOptions.Multiline)]
    private static partial Regex TableRow();

    [GeneratedRegex("\"(LPAD[0-9]+)\"")]
    private static partial Regex IdLiteral();

    [GeneratedRegex(@"^(?<id>LPAD\w+)\s*\|\s*(?<category>[^|]+?)\s*\|\s*(?<severity>\w+)\s*\|", RegexOptions.Multiline)]
    private static partial Regex ReleaseRow();

    /// <summary>What the docs say about one ID.</summary>
    /// <param name="Id">The ID, which is its heading.</param>
    /// <param name="Severity">The word in bold it starts with.</param>
    /// <param name="Text">All of it.</param>
    /// <param name="Url">The address of the heading.</param>
    private sealed record Entry(string Id, string Severity, string Text, string Url);
}
