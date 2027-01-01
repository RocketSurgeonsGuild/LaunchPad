using System.Runtime.CompilerServices;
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

    // What an assembly has doesn't change, and its symbols outlive an edit.
    private static readonly ConditionalWeakTable<IAssemblySymbol, StrongBox<bool>> InLibrary = new();

    /// <summary>Whether a property of a project or of what it references may have one of the attributes, which is no in most projects. It is found without binding anything.</summary>
    /// <param name="project">The project. A property the compiler adds, as it does to a record, has none of them.</param>
    public static bool IsUsedIn(IAssemblySymbol project) =>
        Properties(project).Any(static p => !p.DeclaringSyntaxReferences.IsEmpty && p.MayHave(static name => name is "ApiIgnore" or "ApiService" or "FromServices"))
     || project.Modules.SelectMany(static module => module.ReferencedAssemblySymbols).Any(static library => InLibrary.GetValue(library, static z => new(IsUsedInLibrary(z))).Value);

    // LaunchPad's attributes are in each assembly that uses them, or in one that lets it see its internals.
    private static bool IsUsedInLibrary(IAssemblySymbol library) =>
        ( library.References("Microsoft.AspNetCore.Mvc.Core") || Declares(library) || library.Modules.SelectMany(static module => module.ReferencedAssemblySymbols).Any(Declares) )
     && Properties(library).Any(static p => OwnAttribute(p) is { });

    private static bool Declares(IAssemblySymbol library) => library.GetTypeByMetadataName(KnownNames.ApiIgnoreAttribute) is { };

    private static IEnumerable<IPropertySymbol> Properties(IAssemblySymbol assembly) => AssemblyTypes.Of(assembly, CancellationToken.None).SelectMany(static t => t.GetMembers()).OfType<IPropertySymbol>();

    private static string? OwnAttribute(IPropertySymbol member)
    {
        var attributes = member.GetAttributes();
        return attributes.Any(static a => a.AttributeClass.Is(KnownNames.ApiIgnoreAttribute)) ? KnownNames.ApiIgnoreAttribute
            : attributes.Any(static a => a.AttributeClass.Is(KnownNames.ApiServiceAttribute) || a.AttributeClass.Is(FromServicesAttribute)) ? KnownNames.ApiServiceAttribute
            : null;
    }
}
