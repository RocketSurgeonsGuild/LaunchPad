using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>What the response of a mediator request can say of a request that breaks its rules.</summary>
internal static class ValidatedResponses
{
    private const string UnprocessableEntity = "Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity";
    private const string Problem = "Rocket.Surgery.LaunchPad.Foundation.Problem";

    /// <summary>The response of a request that answers once, or <see langword="null" /> for any other type.</summary>
    public static ITypeSymbol? Of(INamedTypeSymbol request)
    {
        ITypeSymbol? response = null;
        foreach (var implemented in request.AllInterfaces)
        {
            foreach (var kind in MediatorLibraries.Keryx.Requests)
            {
                if (kind.Shape != MediatorRequestShape.Unary) continue;
                if (implemented.Is(kind.MetadataName) && implemented.TypeArguments.Length > kind.ResponseTypeArgumentIndex)
                {
                    response = implemented.TypeArguments[kind.ResponseTypeArgumentIndex];
                }
            }
        }

        return response;
    }

    /// <summary>
    ///     The union that carries the failures, or <see langword="null" /> for a response that can't: it isn't a union, or has neither an
    ///     <c>UnprocessableEntity</c> nor a <c>Problem</c> case. The <c>Outcome</c> of a received event carries them as its <c>Reject</c>.
    /// </summary>
    public static ITypeSymbol? Carrier(ITypeSymbol response) =>
        UnionResults.TryRead(response, out var union, out var cases, out _) && ( response.Is(EventNames.Outcome) || cases.Any(c => c.Is(UnprocessableEntity) || c.Is(Problem)) )
            ? union
            : null;

    /// <summary>
    ///     Whether a request is read at this declaration. The generators are given each declaration that has a base list, and a partial type
    ///     has its request interface on one of its parts, which need not be the first.
    /// </summary>
    public static bool IsRead(INamedTypeSymbol request, TypeDeclarationSyntax declaration) =>
        request.DeclaringSyntaxReferences.Select(static z => z.GetSyntax()).OfType<TypeDeclarationSyntax>().FirstOrDefault(static z => z.BaseList is { }) == declaration;

    /// <summary>A request of this compilation whose response can't carry the failures of its rules, if it turns out to have some.</summary>
    public static UnansweredRequest? Unanswered(GeneratorSyntaxContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        // Nobody sends an abstract request or an interface: what derives from it has its rules, and is looked at itself.
        return context.SemanticModel.GetDeclaredSymbol(declaration) is INamedTypeSymbol { IsAbstract: false } request
         && IsRead(request, declaration)
         && Unanswered(request, request.Locations.FirstOrDefault()) is { } diagnostic
                ? new(request.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), diagnostic)
                : null;
    }

    /// <summary>LPAD1045 for a request whose response can't carry the failures, or <see langword="null" />.</summary>
    /// <param name="request">A type that has rules.</param>
    /// <param name="location">Where to report it.</param>
    public static DiagnosticModel? Unanswered(INamedTypeSymbol request, Location? location) =>
        Of(request) is { } response && Carrier(response) is null
            ? DiagnosticModel.Create(ApiDiagnostics.ValidatedRequestWithoutCase, location, request.ToDisplayString(), response.ToDisplayString())
            : null;
}

/// <summary>A request whose response can't carry the failures of its rules.</summary>
/// <param name="Type">The request, as generated code names it: what the generator knows a validated type by.</param>
/// <param name="Diagnostic">What is reported when the request has rules.</param>
internal sealed record UnansweredRequest(string Type, DiagnosticModel Diagnostic);
