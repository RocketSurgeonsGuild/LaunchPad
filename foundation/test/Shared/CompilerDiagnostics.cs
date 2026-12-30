using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.TestSupport;

/// <summary>
///     What the compiler says about a project whose files a generator wrote. An application that treats warnings as errors can't build with a
///     warning in a generated file, and can't change the file either, so a test names each error and warning it expects.
/// </summary>
internal static class CompilerDiagnostics
{
    /// <summary>
    ///     Fails for every error and warning of the compiler whose ID is not <paramref name="expected" />, wherever it is, and for an expected one
    ///     it doesn't report.
    /// </summary>
    /// <exception cref="InvalidOperationException">The compiler reports something else than expected.</exception>
    public static void AssertCompiles(Compilation compilation, IReadOnlyCollection<string> expected, CancellationToken cancellationToken = default)
    {
        var reported = compilation
                      .GetDiagnostics(cancellationToken)
                      // CS1701 and CS1702 are assembly version unification, which the .NET SDK leaves out of every build (NoWarn)
                      .Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && !diagnostic.IsSuppressed && diagnostic.Id is not ( "CS1701" or "CS1702" ))
                      .ToArray();
        string[] problems =
        [
            .. reported.Where(diagnostic => !expected.Contains(diagnostic.Id)).Select(static diagnostic => diagnostic.ToString()),
            .. expected.Except(reported.Select(static diagnostic => diagnostic.Id)).Select(static id => $"{id} was expected, but the compiler doesn't report it."),
        ];
        if (problems.Length > 0) throw new InvalidOperationException("The project does not compile as its test expects:\n" + string.Join('\n', problems));
    }
}
