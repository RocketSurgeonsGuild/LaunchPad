using System.Runtime.CompilerServices;

using Rocket.Surgery.LaunchPad.Testing;

namespace Hosting.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        SnapshotDefaults.Apply();
        // "no templates" is the result several tests are about: keep it in the snapshot instead of leaving the property out
        VerifierSettings.DontIgnoreEmptyCollections();
    }
}
