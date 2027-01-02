using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Features;

/// <summary>What is wrong with the features a project turned off (LPAD7001 and up).</summary>
internal static class FeatureDiagnostics
{
    private const string Category = "LaunchPad.Features";

    public static readonly DiagnosticDescriptor FeatureIsOff = new(
        "LPAD7001",
        "Feature is used and turned off",
        "{0} uses {1}, and {2} is false in this project, so LaunchPad generates nothing for it; remove the setting, or what uses the feature",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A project turns a feature it doesn't use off with LaunchPadEnable{Feature}=false, which leaves out its package, its generators and its joints. What the project declares for such a feature does nothing.",
        helpLinkUri: HelpLinks.Of("LPAD7001")
    );

    public static readonly DiagnosticDescriptor LibraryNeedsFeature = new(
        "LPAD7001",
        "Feature is used and turned off",
        "{0} uses {1} ({2}), and {3} is false in this application, so the application leaves out what the library needs; remove the setting",
        Category,
        DiagnosticSeverity.Error,
        true,
        "A project turns a feature it doesn't use off with LaunchPadEnable{Feature}=false, which leaves out its package, its generators and its joints. An application's libraries need those of the application: nothing validates their requests where it turned validation off.",
        helpLinkUri: HelpLinks.Of("LPAD7001"),
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
}
