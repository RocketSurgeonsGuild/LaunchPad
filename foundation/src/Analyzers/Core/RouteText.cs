namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>Reads and joins routes.</summary>
internal static class RouteText
{
    /// <summary>
    ///     The path segment of an API version: <c>v</c> and the version, without a minor version of 0, so "2.0" is <c>v2</c> and "2.1" is
    ///     <c>v2.1</c>. A status ("2.0-beta") stays.
    /// </summary>
    public static string VersionSegment(string version)
    {
        version = version.Trim().TrimStart('v', 'V');
        var status = version.IndexOf('-');
        var number = status < 0 ? version : version[..status];
        var suffix = status < 0 ? "" : version[status..];
        var dot = number.IndexOf('.');
        if (dot > 0 && number[( dot + 1 )..] == "0") number = number[..dot];
        return "v" + number + suffix;
    }

    public static string Join(params string?[] parts) =>
        string.Join("/", parts.Where(p => p is { Length: > 0 }).Select(p => p!.Trim('/')).Where(p => p.Length > 0));

    /// <summary>Route tokens in order: {id}, {id:guid}, {id?} and {*rest} all yield the name.</summary>
    public static IEnumerable<string> Tokens(string route)
    {
        var start = -1;
        for (var i = 0; i < route.Length; i++)
        {
            if (route[i] == '{')
            {
                start = i + 1;
            }
            else if (route[i] == '}' && start >= 0)
            {
                var token = route[start..i].TrimStart('*');
                var end = token.IndexOfAny([':', '?', '=']);
                yield return end >= 0 ? token[..end] : token;
                start = -1;
            }
        }
    }
}
