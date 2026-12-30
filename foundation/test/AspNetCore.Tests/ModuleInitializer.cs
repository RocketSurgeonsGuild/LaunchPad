using System.Runtime.CompilerServices;

using Rocket.Surgery.LaunchPad.Testing;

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
