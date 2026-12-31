using Microsoft.CodeAnalysis;

namespace Generators.TestSupport;

/// <summary>How the generator tests write their snapshots.</summary>
/// <remarks>
///     <see cref="GeneratorTest" /> applies them before its first test. They are no module initializer, which would change the settings of a
///     suite that has its own as soon as it uses anything of this project.
/// </remarks>
internal static class SnapshotSettings
{
    // Info and up, so warnings (LPAD1015, LPAD1023, LPAD1030, ...) are part of every snapshot, not only errors.
    public static void Apply() => GeneratorSnapshotDefaults.Apply(DiagnosticSeverity.Info);
}
