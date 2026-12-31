using System.Runtime.CompilerServices;

namespace Spatial.Serilog.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => SnapshotDefaults.Apply();
}
