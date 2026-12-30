using System.Runtime.CompilerServices;

using Microsoft.CodeAnalysis;

namespace Primitives.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => GeneratorSnapshotDefaults.Apply(DiagnosticSeverity.Error);
}
