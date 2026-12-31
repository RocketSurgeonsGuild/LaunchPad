using DiffEngine;

namespace Rocket.Surgery.LaunchPad.Testing;

/// <summary>
///     How the tests write their snapshots: the ones of a test are in the <c>snapshots</c> folder beside its file, named after its class and method.
///     A test project with snapshots calls <see cref="Apply" /> in a module initializer, which has only what the project does differently.
/// </summary>
internal static class SnapshotDefaults
{
    /// <summary>
    ///     Applies the settings.
    /// </summary>
    public static void Apply()
    {
        DiffRunner.Disabled = true;
        VerifierSettings.UseTextDiffFormat(TextDiffFormat.Compact);
        VerifierSettings.DontScrubDateTimes();
        DerivePathInfo(
            (sourceFile, _, type, method) => new(
                Path.Combine(Path.GetDirectoryName(sourceFile)!, "snapshots"),
                type.IsNested ? $"{type.ReflectedType!.Name}.{type.Name}" : type.Name,
                method.Name
            )
        );
    }
}
