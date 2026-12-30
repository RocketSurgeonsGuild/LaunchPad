using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>What kind of project is compiled, for a rule that is about applications or about libraries only.</summary>
internal static class ProjectKind
{
    private const string OutputTypeProperty = "build_property.OutputType";
    private const string IsTestProjectProperty = "build_property.IsTestProject";

    /// <summary>
    ///     Whether the project is an application: by its <c>OutputType</c> when the build makes that visible (Foundation's targets do), otherwise by
    ///     what the compilation is built as.
    /// </summary>
    public static bool IsApplication(Compilation compilation, AnalyzerConfigOptions options) =>
        options.TryGetValue(OutputTypeProperty, out var outputType) && !string.IsNullOrEmpty(outputType)
            ? outputType.Equals("Exe", StringComparison.OrdinalIgnoreCase)
           || outputType.Equals("WinExe", StringComparison.OrdinalIgnoreCase)
           || outputType.Equals("AppContainerExe", StringComparison.OrdinalIgnoreCase)
            : compilation.Options.OutputKind is OutputKind.ConsoleApplication or OutputKind.WindowsApplication or OutputKind.WindowsRuntimeApplication;

    /// <summary>Whether it is a test project. Joinery.Dovetail makes <c>IsTestProject</c> visible to the compiler.</summary>
    public static bool IsTestProject(AnalyzerConfigOptions options) =>
        options.TryGetValue(IsTestProjectProperty, out var value) && bool.TryParse(value, out var isTestProject) && isTestProject;
}
