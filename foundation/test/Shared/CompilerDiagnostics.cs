using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.TestSupport;

/// <summary>
///     What the compiler says about a project whose files a generator wrote. An application that treats warnings as errors can't build with a
///     warning in a generated file, and can't change the file either, so a test names each error and warning it expects.
/// </summary>
internal static class CompilerDiagnostics
{
    /// <summary>What a test names an error or a warning with that the compiler reports in a file a generator wrote.</summary>
    public static string InGeneratedFile(string id) => id + " in a generated file";

    /// <summary>
    ///     Fails for every error and warning of the compiler that is not <paramref name="expected" />, and for an expected one it doesn't report.
    ///     An ID alone is one in the source; <see cref="InGeneratedFile" /> names one in what a generator wrote.
    /// </summary>
    /// <param name="input">The project before the generators ran.</param>
    /// <param name="output">The project with what they wrote.</param>
    /// <param name="expected">What the compiler has to report.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="InvalidOperationException">The compiler reports something else than expected.</exception>
    public static void AssertCompiles(Compilation input, Compilation output, IReadOnlyCollection<string> expected, CancellationToken cancellationToken = default)
    {
        var reported = AsAnApplication(output)
                      .GetDiagnostics(cancellationToken)
                      .Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && !diagnostic.IsSuppressed && !IsLeftOut(diagnostic.Id))
                      .Select(diagnostic => (Diagnostic: diagnostic, IsGenerated: diagnostic.Location.SourceTree is { } tree && !IsSource(tree.FilePath)))
                      // The source of a test needs no documentation.
                      .Where(static report => report.IsGenerated || !IsDocumentation(report.Diagnostic.Id))
                      .Select(static report => (report.Diagnostic, Name: report.IsGenerated ? InGeneratedFile(report.Diagnostic.Id) : report.Diagnostic.Id))
                      .ToArray();
        string[] problems =
        [
            .. reported.Where(report => !expected.Contains(report.Name)).Select(static report => report.Diagnostic.ToString()),
            .. expected.Except(reported.Select(static report => report.Name)).Select(static name => $"{name} was expected, but the compiler doesn't report it."),
        ];
        if (problems.Length > 0) throw new InvalidOperationException("The project does not compile as its test expects:\n" + string.Join('\n', problems));

        bool IsSource(string path) => input.SyntaxTrees.Any(tree => tree.FilePath == path);
    }

    // Assembly version unification, which the .NET SDK leaves out of every build (NoWarn).
    private static bool IsLeftOut(string id) => id is "CS1701" or "CS1702";

    /// <summary>Whether a warning is about an XML comment, or one that isn't there.</summary>
    public static bool IsDocumentation(string id) => id is "CS0419" or "CS1658" or "CS1734" or "CS1735" || ( string.CompareOrdinal(id, "CS1570") >= 0 && string.CompareOrdinal(id, "CS1592") <= 0 );

    // As the .NET SDK compiles a library that writes its documentation file: with every warning of the compiler, those about XML comments too.
    private static Compilation AsAnApplication(Compilation compilation)
    {
        var options = (CSharpCompilationOptions)compilation.Options;
        if (options.WarningLevel == LatestWarningLevel && compilation.SyntaxTrees.All(static tree => tree.Options.DocumentationMode == DocumentationMode.Diagnose)) return compilation;
        var trees = compilation.SyntaxTrees.Select(static tree => tree.WithRootAndOptions(tree.GetRoot(), ( (CSharpParseOptions)tree.Options ).WithDocumentationMode(DocumentationMode.Diagnose)));
        return compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(trees).WithOptions(options.WithWarningLevel(LatestWarningLevel));
    }

    /// <summary>The level the .NET SDK compiles with, which has every warning of its compiler; the one Roslyn starts from has those of long ago.</summary>
    public const int LatestWarningLevel = 9999;
}
