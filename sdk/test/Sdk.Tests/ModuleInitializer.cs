using System.Runtime.CompilerServices;

using Microsoft.Build.Utilities.ProjectCreation;


using Rocket.Surgery.LaunchPad.Testing;

namespace Sdk.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        // MSBuild.ProjectCreation compiles against MSBuild without shipping it: load it from the installed .NET SDK before it is used.
        MSBuildAssemblyResolver.Register();
        SnapshotDefaults.Apply();
        // each test runs once per target framework of the throwaway projects (TargetFrameworksAttribute), and the runs share a snapshot
        VerifierSettings.IgnoreConstructorParameters();
        VerifierSettings.DisableRequireUniquePrefix();
        // "no hosts" is the result several tests are about: keep it in the snapshot instead of leaving the property out
        VerifierSettings.DontIgnoreEmptyCollections();
    }
}
