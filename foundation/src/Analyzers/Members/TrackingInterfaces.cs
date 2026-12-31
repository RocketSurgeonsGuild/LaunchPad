using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     Finds <c>IPropertyTracking&lt;T&gt;</c> and <c>IOptionalTracking&lt;T&gt;</c> by their symbols, however the source names them: by a
///     simple name, with their namespace or through an alias.
/// </summary>
internal static class TrackingInterfaces
{
    public static bool IsPropertyTracking(INamedTypeSymbol type) =>
        type is { MetadataName: "IPropertyTracking`1", ContainingAssembly.Name: "Rocket.Surgery.LaunchPad.Foundation", };

    public static bool IsOptionalTracking(INamedTypeSymbol type) =>
        type is { MetadataName: "IOptionalTracking`1", ContainingAssembly.Name: "Rocket.Surgery.LaunchPad.HotChocolate", };

    /// <summary>The type whose changes a type tracks, or null when it doesn't implement <c>IPropertyTracking&lt;T&gt;</c> itself.</summary>
    public static INamedTypeSymbol? PropertyTrackingTarget(INamedTypeSymbol type) => Target(type, IsPropertyTracking);

    /// <summary>The type an input makes, or null when it doesn't implement <c>IOptionalTracking&lt;T&gt;</c> itself.</summary>
    public static INamedTypeSymbol? OptionalTrackingTarget(INamedTypeSymbol type) => Target(type, IsOptionalTracking);

    /// <summary>Whether the base list of this declaration, and not of another part of the type, names the interface.</summary>
    public static bool IsDeclaredOn(TypeDeclarationSyntax declaration, SemanticModel model, Func<INamedTypeSymbol, bool> isInterface, CancellationToken cancellationToken)
    {
        if (declaration.BaseList is not { } baseList) return false;
        foreach (var type in baseList.Types)
        {
            if (model.GetTypeInfo(type.Type, cancellationToken).Type is INamedTypeSymbol named && isInterface(named)) return true;
        }

        return false;
    }

    private static INamedTypeSymbol? Target(INamedTypeSymbol type, Func<INamedTypeSymbol, bool> isInterface)
    {
        foreach (var implemented in type.Interfaces)
        {
            if (isInterface(implemented)) return implemented.TypeArguments[0] as INamedTypeSymbol;
        }

        return null;
    }
}
