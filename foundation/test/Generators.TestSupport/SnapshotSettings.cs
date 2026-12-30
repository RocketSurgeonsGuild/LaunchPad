using System.Text.RegularExpressions;

using DiffEngine;

using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

namespace Generators.TestSupport;

/// <summary>How the generator tests write their snapshots: the ones of a test are in the <c>snapshots</c> folder beside its file.</summary>
/// <remarks>
///     <see cref="GeneratorTest" /> applies them before its first test. They are no module initializer, which would change the settings of a
///     suite that has its own as soon as it uses anything of this project.
/// </remarks>
internal static partial class SnapshotSettings
{
    public static void Apply()
    {
        // Info and up, so warnings (LPAD1015, LPAD1023, LPAD1030, ...) are part of every snapshot, not only errors.
        VerifyGeneratorTextContext.Initialize(DiagnosticSeverity.Info, Customizers.Empty);
        // A code fix's edits are a diff of the original and fixed syntax trees, which Roslyn computes differently once it has re-parsed an
        // evicted tree (under load): the fixed document itself, snapshotted in full, is what the snapshot pins.
        VerifierSettings.IgnoreMember("TextChanges");
        DiffRunner.Disabled = true;
        DerivePathInfo((sourceFile, _, type, method) => new(Path.Combine(Path.GetDirectoryName(sourceFile)!, "snapshots"), type.Name, method.Name));
        // The generators stamp their assembly or file version into [GeneratedCode] (and the GeneratedCodeAttribute endpoint metadata).
        VerifierSettings.AddScrubber(
            builder =>
            {
                var scrubbed = GeneratedCodeVersion().Replace(builder.ToString(), "$1\"version\")");
                builder.Clear().Append(scrubbed);
            }
        );
    }

    [GeneratedRegex("""(GeneratedCode(?:Attribute)?\("Rocket\.Surgery\.LaunchPad\.(?:Api|Analyzers|Events)[^"]*", )"[^"]*"\)""")]
    private static partial Regex GeneratedCodeVersion();
}
