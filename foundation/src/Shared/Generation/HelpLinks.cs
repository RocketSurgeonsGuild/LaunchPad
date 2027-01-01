namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>Where LaunchPad's docs site describes a diagnostic: the page of its block of IDs, at the heading of its own.</summary>
internal static class HelpLinks
{
    private const string Site = "https://rocketsurgeonsguild.github.io/LaunchPad/diagnostics/";

    /// <summary>The page and heading of an ID, such as <c>LPAD3101</c>. A block has a page of its own in <c>docs/src/content/docs/diagnostics</c>.</summary>
    public static string Of(string id) => Site + Page(id) + "/#" + id.ToLowerInvariant();

    private static string Page(string id) => id["LPAD".Length] switch
    {
        '0' => "members",
        '1' => "operations",
        '2' => "domain-primitives",
        '3' => "validation",
        '4' => "events",
        '5' => "entity-framework",
        '6' => "authorization",
        '7' => "features",
        _ => throw new ArgumentException($"{id} is in no block of diagnostics that has a page.", nameof(id)),
    };
}
