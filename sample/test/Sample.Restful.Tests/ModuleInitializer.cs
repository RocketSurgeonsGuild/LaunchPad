using System.Runtime.CompilerServices;

using Rocket.Surgery.LaunchPad.Testing;

namespace Sample.Restful.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        SnapshotDefaults.Apply();
        VerifierSettings.SortJsonObjects();
        VerifierSettings.SortPropertiesAlphabetically();
    }
}
