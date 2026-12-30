using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>The settings of an attribute, by name.</summary>
internal static class AttributeSettings
{
    /// <summary>
    ///     The value of each setting, the first where one is written twice. That is the compiler's error (CS0643) and common in the middle of an
    ///     edit, so a generator carries on with it: failing would take all the files it writes out of the project.
    /// </summary>
    public static Dictionary<string, TypedConstant> Of(AttributeData attribute)
    {
        var settings = new Dictionary<string, TypedConstant>(StringComparer.Ordinal);
        foreach (var setting in attribute.NamedArguments)
        {
            if (!settings.ContainsKey(setting.Key)) settings.Add(setting.Key, setting.Value);
        }

        return settings;
    }
}
