using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Mediator;

/// <summary>How a type is a request: the shape of its answer, and the response as the request interface has it (null for a request without one).</summary>
internal readonly record struct Request(MediatorRequestShape Shape, ITypeSymbol? Response);

/// <summary>The one place that knows whether a type is a request of the mediator, and what it answers.</summary>
internal static class Requests
{
    /// <summary>Whether a project references Keryx. Without it a host serves nothing (LPAD1002), and no patch handler is written.</summary>
    public static bool HasMediator(Compilation compilation) => compilation.GetTypeByMetadataName(KeryxMediator.SenderType) is { };

    /// <summary>
    ///     Every request interface of a type. One that is answered once comes first and a stream last, whatever the order they are written in.
    /// </summary>
    public static IEnumerable<Request> All(ITypeSymbol type) =>
        KeryxMediator.Requests.SelectMany(
            kind => type.AllInterfaces.Where(implemented => implemented.Is(kind.MetadataName))
                        .Select(implemented => new Request(kind.Shape, kind.Shape is MediatorRequestShape.Void ? null : implemented.TypeArguments[kind.ResponseTypeArgumentIndex]))
        );

    /// <summary>What the generated servers send a type as, which is the first of <see cref="All" />, or null when it isn't a request.</summary>
    public static Request? Of(ITypeSymbol type)
    {
        foreach (var request in All(type)) return request;
        return null;
    }

    /// <summary>The response of a request that is answered once with one, or null for a stream, a request without a response and any other type.</summary>
    public static ITypeSymbol? AnsweredOnce(ITypeSymbol type) => Of(type) is { Shape: MediatorRequestShape.Unary, Response: { } response } ? response : null;
}

/// <summary>Finds the mediator's requests among the types of a compilation.</summary>
internal sealed class RequestTypes(ImmutableHashSet<string> mediators)
{
    /// <summary>Null when the compilation doesn't reference the mediator.</summary>
    public static RequestTypes? Find(Compilation compilation)
    {
        var mediators = KeryxMediator.Requests.SelectMany(kind => compilation.GetTypesByMetadataName(kind.MetadataName)).Select(request => request.ContainingAssembly.Name).ToImmutableHashSet(StringComparer.Ordinal);
        return mediators.IsEmpty ? null : new(mediators);
    }

    /// <summary>Whether a class or struct is a request, or an abstract base of some.</summary>
    public bool Contains(ITypeSymbol type) => type is { TypeKind: TypeKind.Class or TypeKind.Struct } && Requests.Of(type) is { };

    /// <summary>A request declared in a class, at any depth, or null.</summary>
    public INamedTypeSymbol? Within(INamedTypeSymbol type) =>
        type.GetTypeMembers().Select(nested => Contains(nested) ? nested : Within(nested)).FirstOrDefault(nested => nested is { });

    /// <summary>The referenced assemblies that can declare a request or a behavior.</summary>
    public IEnumerable<IAssemblySymbol> Libraries(Compilation compilation) =>
        compilation.SourceModule.ReferencedAssemblySymbols.Where(assembly => mediators.Any(assembly.References));
}
