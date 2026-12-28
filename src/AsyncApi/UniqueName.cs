using System.Text.RegularExpressions;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>A key of one of the document's maps, which may hold letters, digits, dots, hyphens and underscores.</summary>
internal static partial class UniqueName
{
    /// <summary>The name without the characters a key can't have, and with a number when it is taken.</summary>
    public static string Of(string name, Func<string, bool> isTaken)
    {
        name = NotInAKey.Replace(name, "");
        var unique = name;
        for (var number = 2; isTaken(unique); number++) unique = name + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return unique;
    }

    [GeneratedRegex(@"[^a-zA-Z0-9.\-_]")]
    private static partial Regex NotInAKey { get; }
}
