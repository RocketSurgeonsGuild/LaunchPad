using System.Runtime.CompilerServices;

namespace NodaTime.Serilog.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => SnapshotDefaults.Apply();
}
