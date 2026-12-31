using System.Runtime.CompilerServices;

using Microsoft.CodeAnalysis;

namespace Validation.Analyzers.Tests;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init() => GeneratorSnapshotDefaults.Apply(DiagnosticSeverity.Warning);
}
