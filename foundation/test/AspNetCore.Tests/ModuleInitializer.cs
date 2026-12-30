using System.Runtime.CompilerServices;

namespace AspNetCore.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        SnapshotDefaults.Apply();
        VerifySystemJson.Initialize();
        VerifyNewtonsoftJson.Initialize();
    }
}
