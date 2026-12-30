using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>How a response says that a caller is refused: the generator writes it, and the analyzer reports a response that can't.</summary>
/// <param name="Union">The response, without the <c>?</c> of a nullable one.</param>
/// <param name="Unauthorized">The case a caller who isn't signed in is answered with, fully qualified, or null when there is none.</param>
/// <param name="Forbidden">The case a caller who may not send the request is answered with, or null.</param>
internal sealed record RefusalCases(INamedTypeSymbol Union, string? Unauthorized, string? Forbidden)
{
    /// <summary>The cases of a response, or null when it isn't a union.</summary>
    public static RefusalCases? Read(ITypeSymbol response)
    {
        if (!UnionResults.TryRead(response, out var union, out var cases, out _) || !CanBeMade(union)) return null;
        var problem = Case(UnionResults.Problem);
        return new(union, Case(AccessStatements.Unauthorized) ?? problem, Case(AccessStatements.Forbidden) ?? problem);

        string? Case(string name) => cases.Any(c => c.Is(name)) ? "global::" + name : null;
    }

    // A hand-written union can ask for more than its case.
    private static bool CanBeMade(INamedTypeSymbol union)
    {
        if (union.IsAbstract) return false;
        if (union.InstanceConstructors.Where(constructor => constructor.Parameters.Length == 1).All(constructor => constructor.GetAttributes().Any(a => a.AttributeClass.Is("System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute")))) return true;
        for (var type = union; type is { SpecialType: SpecialType.None }; type = type.BaseType)
        {
            if (type.GetMembers().Any(member => member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true })) return false;
        }

        return true;
    }

    /// <summary>The response of a request that is answered once with a value. A refused stream, or a request with no response, throws.</summary>
    public static ITypeSymbol? ResponseOf(INamedTypeSymbol request)
    {
        foreach (var implemented in request.AllInterfaces)
        {
            foreach (var kind in MediatorLibraries.Keryx.Requests)
            {
                if (kind.Shape is MediatorRequestShape.Unary && implemented.Is(kind.MetadataName)) return implemented.TypeArguments[kind.ResponseTypeArgumentIndex];
            }
        }

        return null;
    }
}
