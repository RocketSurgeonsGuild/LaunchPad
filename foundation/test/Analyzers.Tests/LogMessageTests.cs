using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Analyzers.Tests;

/// <summary>What the packages log, read from their sources.</summary>
public partial class LogMessageTests
{
    private static readonly string[] _sources = ["*.cs", "*.cs.template"];

    // Every log entry has an EventId of its own, which logging libraries such as Serilog put in place of the message's.
    [Test]
    public async Task Should_Not_Name_A_Placeholder_Like_The_Id_Of_The_Log_Entry()
    {
        var root = Path.Combine(RepositoryRoot(), "src");
        var files = _sources
                   .SelectMany(pattern => Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories))
                   .Select(path => Path.GetRelativePath(root, path))
                   .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(folder => folder is "obj" or "bin"))
                   .ToArray();

        await files.Length.Should().BeGreaterThan(100);
        await files.SelectMany(path => Literals(root, path)).Should().BeEmpty();
    }

    // The literals alone: in an interpolated string it is a variable.
    private static IEnumerable<string> Literals(string root, string path) =>
        CSharpSyntaxTree
           .ParseText(File.ReadAllText(Path.Combine(root, path)), new(LanguageVersion.Preview))
           .GetRoot()
           .DescendantTokens()
           .Where(token => token.Kind() is SyntaxKind.StringLiteralToken or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken)
           .Where(token => Placeholder().IsMatch(token.ValueText))
           .Select(token => $"{path}: {token.ValueText}");

    // With what a placeholder can have around its name: {@EventId}, {EventId,10} and {EventId:D}.
    [GeneratedRegex(@"\{[@$]?EventId[},:]", RegexOptions.IgnoreCase)]
    private static partial Regex Placeholder();

    private static string RepositoryRoot([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
