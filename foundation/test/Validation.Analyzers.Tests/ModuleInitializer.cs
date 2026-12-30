using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

using DiffEngine;

using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

namespace Validation.Analyzers.Tests;

public static partial class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        VerifyGeneratorTextContext.Initialize(DiagnosticSeverity.Warning, Customizers.Empty);
        DiffRunner.Disabled = true;
        VerifierSettings.UseTextDiffFormat(TextDiffFormat.Compact);
        DerivePathInfo((sourceFile, _, type, method) => new(Path.Combine(Path.GetDirectoryName(sourceFile)!, "snapshots"), type.Name, method.Name));
        // The [InheritFrom] and [Mutable] generators stamp their assembly's version into [GeneratedCode], which is another one on CI.
        VerifierSettings.AddScrubber(
            builder =>
            {
                var scrubbed = GeneratedCodeVersion().Replace(builder.ToString(), "$1\"version\")");
                builder.Clear().Append(scrubbed);
            }
        );
    }

    [GeneratedRegex("""(GeneratedCode\("Rocket\.Surgery\.LaunchPad\.Analyzers", )"[^"]*"\)""")]
    private static partial Regex GeneratedCodeVersion();
}
