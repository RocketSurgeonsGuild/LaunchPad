using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>The name a call gives the value of a member.</summary>
/// <param name="Name">The name.</param>
/// <param name="Unreadable">The attribute that names it with something that can't be read, where there is one.</param>
internal readonly record struct WireName(string Name, AttributeData? Unreadable)
{
    /// <summary>A header with a meaning of its own has its name; then an attribute says it, then the route, then the member's own name.</summary>
    public static WireName Of(TypeMember member, MemberOrigin origin)
    {
        if (origin.IsEntityTag) return new("If-Match", null);
        if (origin.IsIdempotencyKey) return new("Idempotency-Key", null);
        var attributes = Attributes(member, origin.Source);
        var name = attributes.Select(static a => AttributeSettings.Of(a).Text("Name")).FirstOrDefault(static n => n is { });
        return new(
            ( origin.Source == BindingSource.Route ? origin.Token : name ) ?? OfMember(member, origin.Source),
            attributes.FirstOrDefault(static a => AttributeSettings.Of(a).IsUnreadable("Name"))
        );
    }

    private static string OfMember(TypeMember member, BindingSource source) =>
        source == BindingSource.Body ? Identifiers.JsonCamelCase(member.Name) : Identifiers.CamelCase(member.Name);

    // The attributes that say which header or query string value a member is bound from. Another one with a Name, such as [Display], doesn't.
    private static AttributeData[] Attributes(TypeMember member, BindingSource source)
    {
        string[] names = source is BindingSource.Header ? [KnownNames.ApiHeaderAttribute, "Microsoft.AspNetCore.Mvc.FromHeaderAttribute"]
            : source is BindingSource.Query ? [KnownNames.ApiQueryAttribute, "Microsoft.AspNetCore.Mvc.FromQueryAttribute"]
            : [];
        return [.. member.Attributes.Where(a => a.AttributeClass is { } attribute && names.Contains(attribute.MetadataName()))];
    }
}
