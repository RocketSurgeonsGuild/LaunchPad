using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>The attributes that say that the server fills a member, whatever a caller sends.</summary>
internal static class ServerFilled
{
    private const string FromServicesAttribute = "Microsoft.AspNetCore.Mvc.FromServicesAttribute";

    /// <summary>
    ///     The name of LaunchPad's attribute that says so of a member, or null: <c>[ApiIgnore]</c>, or <c>[ApiService]</c>, which ASP.NET Core's own
    ///     attribute is too. A member that overrides another is what that one is.
    /// </summary>
    /// <param name="member">The member.</param>
    public static string? Attribute(IPropertySymbol member)
    {
        for (var current = member; current is { }; current = current.OverriddenProperty)
        {
            if (OwnAttribute(current) is { } attribute) return attribute;
        }

        return null;
    }

    /// <summary>The attribute a copy of a member needs besides those that are written on the member, or null.</summary>
    /// <param name="member">The member that is copied.</param>
    /// <param name="compilation">The compilation that gets the copy: without the attribute it has no server.</param>
    public static string? InheritedAttribute(IPropertySymbol member, Compilation compilation) =>
        OwnAttribute(member) is null && Attribute(member) is { } attribute && compilation.Assembly.GetTypeByMetadataName(attribute) is { } ? attribute : null;

    private static string? OwnAttribute(IPropertySymbol member)
    {
        var attributes = member.GetAttributes();
        return attributes.Any(static a => a.AttributeClass.Is(KnownNames.ApiIgnoreAttribute)) ? KnownNames.ApiIgnoreAttribute
            : attributes.Any(static a => a.AttributeClass.Is(KnownNames.ApiServiceAttribute) || a.AttributeClass.Is(FromServicesAttribute)) ? KnownNames.ApiServiceAttribute
            : null;
    }
}
