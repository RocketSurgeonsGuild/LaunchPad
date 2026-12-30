using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>Which types travel as they are, where a transport carries a request or a response as one value.</summary>
internal static class WireTypes
{
    /// <summary>A class that is a message of its own: protobuf-net.Grpc serializes it as it is, and HotChocolate makes an object type of it.</summary>
    public static bool IsMessage(ITypeSymbol type) => type is INamedTypeSymbol { TypeKind: TypeKind.Class, SpecialType: SpecialType.None, IsAbstract: false };

    /// <summary>The name of a nested type with its container's in front (<c>CreateRocketRequest</c>), or every <c>X.Request</c> would be one type; null for one that isn't nested.</summary>
    public static string? NestedName(ITypeSymbol? type) => type is INamedTypeSymbol { ContainingType: { } outer } nested ? outer.Name + nested.Name : null;
}
