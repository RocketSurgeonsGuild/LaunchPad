using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers;

namespace Analyzers.Tests;

/// <summary>
///     The generators' <c>SyntaxLayout</c> must write exactly what <c>NormalizeWhitespace</c> writes. The generators' snapshots cover the trees they
///     build; these cover everything else C# can hold (comments, directives, documentation, patterns, queries), using the repository's own
///     sources as the corpus, a case for each folder that has some.
/// </summary>
public class SyntaxLayoutTests
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview, DocumentationMode.Diagnose);

    // SyntaxLayout is internal to the analyzer assembly, which gives the test project no access: its ToText(SyntaxNode, string) is bound once.
    private static readonly Func<SyntaxNode, string, string> ToText = typeof(PropertyTrackingGenerator)
                                                                      .Assembly.GetType("Rocket.Surgery.LaunchPad.Analyzers.SyntaxLayout", throwOnError: true)!
                                                                      .GetMethod("ToText", [typeof(SyntaxNode), typeof(string)])!
                                                                      .CreateDelegate<Func<SyntaxNode, string, string>>();

    // Just below what the repository has (1,166 without the snapshots), and above what is left without any one of its folders. Raise it as the
    // repository grows.
    private const int FewestSources = 1150;

    private static readonly string[] SourceFolders = ["src", "sample", "test"];

    private static readonly string RepositoryRoot = FindRepositoryRoot();

    // git runs once for all cases.
    private static readonly Lazy<string[]> _sources = new(SourceFiles);

    public static IEnumerable<Func<string>> Folders() => _sources.Value.Select(Folder).Distinct(StringComparer.Ordinal).Select(folder => (Func<string>)( () => folder ));

    [Test]
    public async Task Should_Read_The_Sources_Of_The_Whole_Repository()
    {
        await _sources.Value.Length.Should().BeGreaterThanOrEqualTo(FewestSources);
        foreach (var folder in SourceFolders) await _sources.Value.Any(path => path.Split('/').Contains(folder)).Should().BeTrue();
    }

    [Test]
    [MethodDataSource(nameof(Folders))]
    public async Task Should_Lay_Out_The_Trees_Of_A_Folder_As_NormalizeWhitespace_Does(string folder)
    {
        // each file whose layout differs, with the first line that does
        var differences = new List<string>();
        foreach (var path in _sources.Value.Where(path => Folder(path) == folder))
        {
            var root = await CSharpSyntaxTree.ParseText(await File.ReadAllTextAsync(Path.Combine(RepositoryRoot, path)), ParseOptions).GetRootAsync();
            foreach (var newLine in (string[])["\r\n", "\n"])
            {
                try
                {
                    if (Difference(ToText(root, newLine), root.NormalizeWhitespace(eol: newLine).ToFullString(), newLine) is { } difference) differences.Add($"{path}: {difference}");
                }
                catch (Exception exception)
                {
                    // the other files of the folder are still read
                    differences.Add($"{path}: {exception}");
                }
            }
        }

        await differences.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Lay_Out_A_Tree_Built_With_SyntaxFactory_As_NormalizeWhitespace_Does()
    {
        // Built trees carry no whitespace at all, and elastic markers where the factory adds them.
        var root = SyntaxFactory.ParseCompilationUnit(
            """
            namespace A { /// <summary>Doc <see cref="B"/> text</summary>
            public sealed record B(int X) { public int Y { get; init; } = X switch { 1 => 2, _ => 3 }; #region r
            public static B operator +(B a, B b) => new(a.X + b.X) { Y = a.Y is > 1 and < 5 ? 1 : 2 }; #endregion
            } }
            """
        );
        var stripped = (CompilationUnitSyntax)new WhitespaceStripper().Visit(root);

        await ToText(stripped, "\r\n").Should().BeEqualTo(stripped.NormalizeWhitespace().ToFullString());
    }

    private static string? Difference(string written, string expected, string newLine)
    {
        if (written == expected) return null;
        var (lines, others) = (written.Split(newLine), expected.Split(newLine));
        var line = lines.Zip(others).TakeWhile(pair => pair.First == pair.Second).Count();
        return $"line {line + 1} is '{lines.ElementAtOrDefault(line)}' and not '{others.ElementAtOrDefault(line)}'";
    }

    private static string Folder(string path) => path[..path.LastIndexOf('/')];

    // Every tracked C# file below a folder with one of these names, wherever that folder is, but for the snapshots.
    private static string[] SourceFiles()
    {
        using var git = Process.Start(new ProcessStartInfo("git", ["ls-files", "-z", "--", "*.cs"]) { WorkingDirectory = RepositoryRoot, RedirectStandardOutput = true, UseShellExecute = false })!;
        var files = git.StandardOutput.ReadToEnd().Split('\0', StringSplitOptions.RemoveEmptyEntries);
        git.WaitForExit();
        // A file that is deleted and not staged yet is still listed.
        return
        [
            .. files
              .Where(path => Folder("/" + path).Split('/').Intersect(SourceFolders).Any() && !path.EndsWith(".verified.cs", StringComparison.Ordinal))
              .Where(path => File.Exists(Path.Combine(RepositoryRoot, path)))
              .Order(StringComparer.Ordinal),
        ];
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LaunchPad.slnx"))) return directory.FullName;
        }

        throw new InvalidOperationException($"LaunchPad.slnx was not found above {AppContext.BaseDirectory}");
    }

    private sealed class WhitespaceStripper() : CSharpSyntaxRewriter(visitIntoStructuredTrivia: false)
    {
        public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia) =>
            trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia) ? SyntaxFactory.ElasticMarker : trivia;
    }
}
