using System.Runtime.CompilerServices;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     Lets coverage be measured of a test assembly on Linux and macOS, for the templates in it (<c>LaunchPadCoverTestAssembly</c>). With
///     <c>--coverage</c> a test process starts a second one, which runs the tests, and before that the coverage tool writes the instrumented assembly
///     over the file the first one has mapped into memory. What the first process reads from then on is a mix of the two, and it crashes. So it puts
///     a copy in the place of its assembly before anything else runs, and keeps the file it was started from.
/// </summary>
/// <remarks>
///     This relies on how Microsoft.Testing.Extensions.CodeCoverage and Microsoft.Testing.Platform start a run today: the assembly is instrumented
///     after the module initializers of the first process, in place, and the second process has an argument the first one doesn't. When an update
///     changes that, a suite whose tests have all passed ends with exit code 134 or 139, often with a <see cref="BadImageFormatException" />. The way
///     out is to measure no test assemblies, and to give up what only they measure: CONTRIBUTING.md (Coverage) has the steps.
/// </remarks>
internal static class CoveredTestAssembly
{
    [ModuleInitializer]
    internal static void KeepMappedFile()
    {
        var arguments = Environment.GetCommandLineArgs();
        // Not on Windows, where a file that is loaded can't be replaced. Coverage of these assemblies wasn't tried there.
        if (OperatingSystem.IsWindows() || !arguments.Contains("--coverage") || arguments.Contains("--internal-testhostcontroller-pid")) return;

        var assembly = typeof(CoveredTestAssembly).Assembly.Location;
        var copy = $"{assembly}.{Environment.ProcessId}.copy";
        try
        {
            File.Copy(assembly, copy, overwrite: true);
            File.Move(copy, assembly, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Going on would run the tests, and then crash where nobody sees why.
            Console.Error.WriteLine($"No coverage can be measured of {assembly}, as no copy could be put in its place (CoveredTestAssembly.cs): {exception.Message}");
            Environment.Exit(1);
        }
    }
}
