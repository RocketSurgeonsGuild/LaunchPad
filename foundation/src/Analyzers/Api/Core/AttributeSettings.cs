using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>The settings of an attribute, by name, and what each of them says.</summary>
internal static class AttributeSettings
{
    /// <summary>
    ///     The value of each setting, the first where one is written twice. That is the compiler's error (CS0643) and common in the middle of an
    ///     edit, so a generator carries on with it: failing would take all the files it writes out of the project. None without an attribute.
    /// </summary>
    public static Dictionary<string, TypedConstant> Of(AttributeData? attribute)
    {
        var settings = new Dictionary<string, TypedConstant>(StringComparer.Ordinal);
        foreach (var setting in attribute?.NamedArguments ?? [])
        {
            if (!settings.ContainsKey(setting.Key)) settings.Add(setting.Key, setting.Value);
        }

        return settings;
    }

    /// <summary>What is wrong with a setting whose value the generators don't have.</summary>
    public const string ValueNotReadable = "its value can't be read when the server is generated; use a literal, or a constant that no source generator writes";

    /// <summary>
    ///     Whether a setting is there and its value isn't, as with a constant another source generator writes. The compiler is content with it, and
    ///     each of the methods below would answer as if the setting weren't there.
    /// </summary>
    public static bool IsUnreadable(this Dictionary<string, TypedConstant> settings, string name) => settings.TryGetValue(name, out var value) && value.Kind == TypedConstantKind.Error;

    public static string? Text(this Dictionary<string, TypedConstant> settings, string name) => settings.TryGetValue(name, out var value) ? value.Value as string : null;

    public static bool? Flag(this Dictionary<string, TypedConstant> settings, string name) => settings.TryGetValue(name, out var value) && value.Value is bool flag ? flag : null;

    public static int? Number(this Dictionary<string, TypedConstant> settings, string name) => settings.TryGetValue(name, out var value) && value.Value is int number ? number : null;

    public static ITypeSymbol? TypeOf(this Dictionary<string, TypedConstant> settings, string name) => settings.TryGetValue(name, out var value) ? value.Value as ITypeSymbol : null;

    public static string[]? Texts(this Dictionary<string, TypedConstant> settings, string name) =>
        settings.TryGetValue(name, out var value) && value is { Kind: TypedConstantKind.Array, IsNull: false } ? [.. value.Values.Select(item => item.Value).OfType<string>()] : null;

    /// <summary>The name of an attribute as it is written: without its Attribute suffix.</summary>
    public static string NameOf(INamedTypeSymbol attribute) =>
        attribute.Name.EndsWith("Attribute", StringComparison.Ordinal) ? attribute.Name[..^"Attribute".Length] : attribute.Name;
}
