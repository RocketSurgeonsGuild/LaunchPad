using Microsoft.CodeAnalysis;

using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Mediator;

/// <summary>
///     The member of a request that has its idempotency key: the property that implements <c>IIdempotent.IdempotencyKey</c>
///     (docs/adr/0016-idempotency-is-a-mediator-behavior.md). Every generator asks here, so they agree on which member it is.
/// </summary>
internal static class IdempotencyKeyMember
{
    /// <summary>The name of the interface's member, which a property that implements it implicitly has too.</summary>
    public const string Name = "IdempotencyKey";

    /// <summary>Whether a type is a request that must not run twice.</summary>
    /// <param name="type">The type.</param>
    public static bool IsIdempotent(ITypeSymbol type) => Interface(type) is { };

    /// <summary>What implements the key of a request, which is not a property of its own where the request implements it explicitly.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The member, or null for a type that isn't idempotent.</returns>
    public static ISymbol? Implementation(ITypeSymbol request) =>
        Interface(request)?.GetMembers(Name) is [IPropertySymbol key, ..] ? request.FindImplementationForInterfaceMember(key) : null;

    /// <summary>
    ///     Whether a member is the key: a property of the interface's name in a type that implements the interface. A member of that name that is
    ///     copied to another type is one only where that type implements the interface too.
    /// </summary>
    /// <param name="member">The member.</param>
    public static bool Is(IPropertySymbol member) =>
        member is { Name: Name, IsStatic: false, ContainingType: { } type }
     && Implementation(type) is IPropertySymbol implementation
     && SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, member.OriginalDefinition);

    /// <summary>Foundation's <c>IdempotencyKey</c> where a member's type is it, nullable or not, and null for a member of another type.</summary>
    /// <param name="type">The member's type.</param>
    public static ITypeSymbol? KeyType(ITypeSymbol type)
    {
        var underlying = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var argument] } ? argument : type;
        return underlying.Is(KnownNames.IdempotencyKeyType) ? underlying : null;
    }

    /// <summary>
    ///     Whether a type gets its key from LaunchPad's generator: it implements the interface, which no base class of it does, and neither it
    ///     nor a base class has a member of the key's name.
    /// </summary>
    /// <param name="type">The type.</param>
    public static bool NeedsKey(INamedTypeSymbol type)
    {
        if (type is not { TypeKind: TypeKind.Class or TypeKind.Struct, IsStatic: false } || Interface(type) is null) return false;
        if (type.BaseType is { } parent && Interface(parent) is { }) return false;
        for (ITypeSymbol? current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            if (!current.GetMembers(Name).IsEmpty) return false;
        }

        return true;
    }

    private static INamedTypeSymbol? Interface(ITypeSymbol type) =>
        type.AllInterfaces.FirstOrDefault(static i => i.Is(KnownNames.IdempotentInterface)) ?? ( type.Is(KnownNames.IdempotentInterface) ? type as INamedTypeSymbol : null );
}
