using System.Runtime.CompilerServices;

namespace NodaTime.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => SnapshotDefaults.Apply();
}
