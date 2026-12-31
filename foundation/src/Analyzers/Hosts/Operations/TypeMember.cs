using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>A public property of a request or a response, its base types' included, and how a value gets into it.</summary>
/// <param name="Name">The property's name.</param>
/// <param name="Type">Its type.</param>
/// <param name="CanAssign">Whether it can be set at any time.</param>
/// <param name="CanInit">Whether it can only be set where the object is made.</param>
/// <param name="ConstructorIndex">Which parameter of the type's constructor sets it, or -1.</param>
/// <param name="Attributes">The property's attributes.</param>
/// <param name="Symbol">The property.</param>
/// <param name="Parameter">The parameter of the type's constructor that sets it.</param>
internal sealed record TypeMember(string Name, ITypeSymbol Type, bool CanAssign, bool CanInit, int ConstructorIndex, ImmutableArray<AttributeData> Attributes, IPropertySymbol Symbol, IParameterSymbol? Parameter = null)
{
    /// <summary>The members of a type, those of the type itself first.</summary>
    public static List<TypeMember> Of(INamedTypeSymbol type)
    {
        var properties = new List<IPropertySymbol>();
        // A name means what the most derived type that has it says, a field, a method or a property that isn't public as well.
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            var isKnown = names.ToImmutableHashSet(StringComparer.Ordinal);
            properties.AddRange(Properties(current).Where(p => !isKnown.Contains(p.Name)));
            names.UnionWith(properties.Select(static p => p.Name));
            names.UnionWith(current.GetMembers().Where(static m => Hides(m)).Select(static m => m.Name));
        }

        var constructor = ConstructorOf(type, properties);
        return [.. properties.Select(p => Of(p, constructor))];
    }

    /// <summary>A property that <paramref name="constructor" /> sets where it has a parameter of its name.</summary>
    public static TypeMember Of(IPropertySymbol property, IMethodSymbol? constructor)
    {
        var parameter = constructor?.Parameters.FirstOrDefault(c => string.Equals(c.Name, property.Name, StringComparison.OrdinalIgnoreCase));
        return new(
            property.Name,
            property.Type,
            SetMethod(property) is { IsInitOnly: false, DeclaredAccessibility: Accessibility.Public },
            SetMethod(property) is { IsInitOnly: true, DeclaredAccessibility: Accessibility.Public },
            parameter?.Ordinal ?? -1,
            property.GetAttributes(),
            property,
            parameter
        );
    }

    /// <summary>The public constructor with the most parameters that all map to members (a record's primary constructor), which makes the type.</summary>
    public static IMethodSymbol? ConstructorOf(INamedTypeSymbol type, IReadOnlyCollection<IPropertySymbol> properties) =>
        type.InstanceConstructors
            .Where(c => c.DeclaredAccessibility == Accessibility.Public)
            .Where(c => c.Parameters.All(p => properties.Any(m => string.Equals(m.Name, p.Name, StringComparison.OrdinalIgnoreCase))))
            .OrderByDescending(c => c.Parameters.Length)
            .FirstOrDefault();

    private static IEnumerable<IPropertySymbol> Properties(INamedTypeSymbol type) =>
        type.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(static p => p is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } } && p.Name != "EqualityContract");

    // Whether code outside of the type that names a member gets this one and not that of a base type. An override is that of the base type.
    private static bool Hides(ISymbol member) =>
        member is { IsImplicitlyDeclared: false, IsOverride: false, DeclaredAccessibility: Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal };

    // An override that doesn't write the accessor has that of the property it overrides.
    private static IMethodSymbol? SetMethod(IPropertySymbol property)
    {
        for (var current = property; current is { }; current = current.OverriddenProperty)
        {
            if (current.SetMethod is { } method) return method;
        }

        return null;
    }
}
