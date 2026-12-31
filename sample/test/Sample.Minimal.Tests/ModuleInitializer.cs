using System.Runtime.CompilerServices;

using Rocket.Surgery.LaunchPad.Testing;

namespace Sample.Minimal.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => SnapshotDefaults.Apply();
}
