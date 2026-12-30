namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     The names of the files one generator writes, one for each type, made from the type's full name. Roslyn throws for a name with the
///     <c>@</c> of a keyword (<c>My.@event.Launch</c>) and for two names that differ in case only, and the generator then writes nothing at all.
/// </summary>
internal sealed class HintNames
{
    private readonly HashSet<string> _used = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The name of a type's file.</summary>
    /// <param name="fullyQualifiedName">The type's full name, with or without <c>global::</c>.</param>
    /// <param name="suffix">What follows it, such as <c>.MinimalApi.g.cs</c>.</param>
    public string Add(string fullyQualifiedName, string suffix)
    {
        var name = fullyQualifiedName.Replace("global::", "").Replace("@", "");
        var hint = name + suffix;
        for (var i = 2; !_used.Add(hint); i++) hint = $"{name}_{i}{suffix}";
        return hint;
    }
}
