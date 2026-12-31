using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

using Rocket.Surgery.LaunchPad.Testing;

namespace Generators.TestSupport;

/// <summary>
///     <see cref="SnapshotDefaults" /> for the tests of generators, analyzers and code fixes.
/// </summary>
public static partial class GeneratorSnapshotDefaults
{
    /// <summary>
    ///     Applies the settings.
    /// </summary>
    /// <param name="severity">The least severity of the diagnostics a snapshot has.</param>
    public static void Apply(DiagnosticSeverity severity)
    {
        VerifyGeneratorTextContext.Initialize(severity, Customizers.Empty);
        SnapshotDefaults.Apply();
        // A code fix's text changes are Roslyn's diff of the original tree and the fixed one, which comes out differently under load: it scores
        // alignments by nodes from the parser's caches, which tests on other threads fill and evict. The fixed document is a file of its own in
        // the snapshot, so leave the changes out.
        VerifierSettings.IgnoreMember("TextChanges");
        // The generators stamp the version of their assembly into [GeneratedCode] (and into the endpoint metadata of that type), which is another
        // one on CI.
        VerifierSettings.AddScrubber(
            builder =>
            {
                var scrubbed = GeneratedCodeVersion().Replace(builder.ToString(), "$1\"version\")");
                builder.Clear().Append(scrubbed);
            }
        );
    }

    [GeneratedRegex("""(GeneratedCode(?:Attribute)?\("Rocket\.Surgery\.LaunchPad\.(?:Api|Analyzers|Events)[^"]*", )"\d[^"]*"\)""")]
    private static partial Regex GeneratedCodeVersion();
}
