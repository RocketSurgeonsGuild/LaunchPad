using System.Runtime.CompilerServices;

namespace Sample.Core.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => SnapshotDefaults.Apply();
}
