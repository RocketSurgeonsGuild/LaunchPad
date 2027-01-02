using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

namespace Rocket.Surgery.LaunchPad.Analyzers.Features;

/// <summary>Which features a type needs, by what it says of itself.</summary>
/// <remarks>
///     OpenAPI isn't among them: it describes what is there, and a project that leaves it out has no documents. Of a JSON context only
///     <c>[IncludeInJsonContext]</c> is, as LPAD1030 reports a body no context declares.
/// </remarks>
internal static class FeatureUses
{
    private const string FoundationNamespace = "Rocket.Surgery.LaunchPad.Foundation";

    /// <summary>What a type of the project needs. Each is one feature, or several that are all needed.</summary>
    public static IEnumerable<Feature> Of(INamedTypeSymbol type, Compilation compilation)
    {
        foreach (var use in Hosts(type, compilation)) yield return use;
        if (DeclaresRules(type)) yield return Feature.Validation;
        if (!AccessStatements.Rules(type).IsEmpty || AccessStatements.OpenOf(type) is { }) yield return Feature.Authorization;
        if (type.MayHave("Event") && type.GetAttributes().Any(static a => a.AttributeClass.Is(EventNames.EventAttribute))) yield return Feature.Events;
        if (HasKey(type)) yield return Feature.Idempotency;
        if (type.MayHave("InheritFrom", "Mutable") && type.GetAttributes().Any(static a => a.AttributeClass.Is(FoundationNamespace + ".InheritFromAttribute") || a.AttributeClass.Is(FoundationNamespace + ".InheritFromAttribute`1") || a.AttributeClass.Is(FoundationNamespace + ".MutableAttribute") || a.AttributeClass.Is(FoundationNamespace + ".MutableAttribute`1"))) yield return Feature.Members;
        if (type.TypeKind is TypeKind.Class or TypeKind.Struct)
        {
            if (type.Interfaces.Any(static i => i.OriginalDefinition.Is(FoundationNamespace + ".IPropertyTracking`1"))) yield return Feature.Members;
            if (type.Interfaces.Any(static i => i.OriginalDefinition.Is("Rocket.Surgery.LaunchPad.HotChocolate.IOptionalTracking`1"))) yield return Feature.Members | Feature.HotChocolate;
        }

        if (type.MayHave("IncludeInJsonContext") && type.GetAttributes().Any(static a => a.AttributeClass.Is(FoundationNamespace + ".IncludeInJsonContextAttribute"))) yield return Feature.JsonContexts;
    }

    /// <summary>
    ///     What a type of a library needs the application to have. The library was compiled with what its own generators wrote, so this is only what
    ///     the application adds: the behaviors of its mediator and the packages of its transports. LPAD6008 is about the access rules.
    /// </summary>
    public static IEnumerable<(INamedTypeSymbol Type, Feature Feature)> InLibrary(INamedTypeSymbol type, Compilation compilation)
    {
        foreach (var use in Hosts(type, compilation)) yield return (type, use);
        // Options are validated by their own validator. A request needs the behavior that asks it.
        if (Validated(type) is { } validated && Requests.Of(validated) is { }) yield return (validated, Feature.Validation);
        if (Requests.Of(type) is { } && HasKey(type)) yield return (type, Feature.Idempotency);
    }

    /// <summary>A feature as a message names it.</summary>
    public static string Describe(Feature feature) =>
        feature switch
        {
            Feature.AspNetCore => "ASP.NET Core",
            Feature.AspNetCoreMvc => "ASP.NET Core MVC",
            Feature.Grpc => "gRPC",
            Feature.HotChocolate => "HotChocolate",
            Feature.Validation => "validation",
            Feature.Authorization => "access rules",
            Feature.Events => "events",
            Feature.EventsAzureServiceBus => "events over Azure Service Bus",
            Feature.Idempotency => "idempotency keys",
            Feature.Members => "copied and tracked members",
            Feature.JsonContexts => "JSON context manifests",
            Feature.None or Feature.OpenApi or Feature.Primitives or _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, null),
        };

    private static IEnumerable<Feature> Hosts(INamedTypeSymbol type, Compilation compilation)
    {
        if (type.MayHave("Operation") && type.GetAttributes().Any(static a => a.AttributeClass.Is(KnownNames.OperationAttribute))) yield return HostInference.Infer(type, compilation).Kind.Needs();
        if (EventNames.EventHost(type) is { }) yield return EventNames.TransportOf(type) is EventTransportKind.AzureServiceBus ? Feature.Events | Feature.EventsAzureServiceBus : Feature.Events;
    }

    private static bool HasKey(INamedTypeSymbol type) =>
        type.GetMembers().OfType<IPropertySymbol>().Any(static property => property.MayHave("IdempotencyKey") && property.GetAttributes().Any(static a => a.AttributeClass.Is(KnownNames.IdempotencyKeyAttribute)));

    private static bool DeclaresRules(INamedTypeSymbol type) =>
        ValidationSymbols.IsValidated(type)
     || type.GetMembers("Validate").OfType<IMethodSymbol>().Any(static method => method.Parameters is [{ Type: INamedTypeSymbol builder }, ..] && ValidationSymbols.Is(builder.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IValidationBuilder"));

    private static INamedTypeSymbol? Validated(INamedTypeSymbol type) =>
        type.GetAttributes().FirstOrDefault(static a => ValidationSymbols.Is(a.AttributeClass, ValidationSymbols.RuntimeNamespace, "GeneratedValidatorAttribute")) is { ConstructorArguments: [{ Value: INamedTypeSymbol validated }] } ? validated : null;
}
