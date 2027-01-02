using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Controllers;

/// <summary>
///     The types an OpenAPI document needs JSON metadata for to describe an action of a hand-written controller: its body and its responses.
/// </summary>
/// <remarks>
///     It follows ASP.NET Core's own reading of an action (<c>ApiResponseTypeProvider</c> and <c>InferParameterBindingInfoConvention</c>), as far
///     as the source tells. Where only the running application knows (whether a parameter is a service, what an API convention or an attribute of
///     the application's own says), the action is taken not to need the type.
/// </remarks>
internal static class ControllerActionTypes
{
    private const string Mvc = "Microsoft.AspNetCore.Mvc.";
    private const string HttpResults = "Microsoft.AspNetCore.Http.HttpResults.";
    private const string ActionResult = Mvc + "IActionResult";
    private const string MinimalApiResult = "Microsoft.AspNetCore.Http.IResult";
    private const string ProducesResponseType = Mvc + "ProducesResponseTypeAttribute";
    private const string ProducesResponseTypeOf = Mvc + "ProducesResponseTypeAttribute`1";
    private const string ProducesDefaultResponseType = Mvc + "ProducesDefaultResponseTypeAttribute";
    private const string ProducesErrorResponseType = Mvc + "ProducesErrorResponseTypeAttribute";
    private const string Produces = Mvc + "ProducesAttribute";

    // ProducesDefaultResponseTypeAttribute.StatusCode, and what [Produces(typeof(T))] is about.
    private const int DefaultResponse = 0;
    private const int Ok = 200;

    /// <summary>A type of an action and where to report it.</summary>
    public readonly record struct ActionType(ITypeSymbol Type, Location Location);

    // A response an attribute declares; a null type is one the attribute left out.
    private readonly record struct Response(int Status, ITypeSymbol? Type, Location Location);

    // The status each of ASP.NET Core's typed results states for its value.
    private static readonly Dictionary<string, int> TypedResults = new(StringComparer.Ordinal)
    {
        [HttpResults + "Ok`1"] = Ok,
        [HttpResults + "ServerSentEventsResult`1"] = Ok,
        [HttpResults + "Created`1"] = 201,
        [HttpResults + "CreatedAtRoute`1"] = 201,
        [HttpResults + "Accepted`1"] = 202,
        [HttpResults + "AcceptedAtRoute`1"] = 202,
        [HttpResults + "BadRequest`1"] = 400,
        [HttpResults + "NotFound`1"] = 404,
        [HttpResults + "Conflict`1"] = 409,
        [HttpResults + "UnprocessableEntity`1"] = 422,
        [HttpResults + "InternalServerError`1"] = 500,
    };

    // LaunchPad's ASP.NET Core package has the metadata of these uploads, streams and file results (FileTypes in foundation/src/AspNetCore), and no other
    // stream, result or collection of uploads. ASP.NET Core has a context of its own for its problem details.
    private const string FormFile = "Microsoft.AspNetCore.Http.IFormFile";
    private static readonly HashSet<string> ResolvedTypes =
    [
        with(StringComparer.Ordinal),
        FormFile, "Microsoft.AspNetCore.Http.IFormFileCollection", "Microsoft.AspNetCore.Http.IFormCollection",
        "System.IO.Stream", "System.IO.MemoryStream", "System.IO.FileStream", "System.IO.Pipelines.PipeReader",
        Mvc + "FileResult", Mvc + "FileContentResult", Mvc + "FileStreamResult", Mvc + "PhysicalFileResult", Mvc + "VirtualFileResult",
        HttpResults + "FileContentHttpResult", HttpResults + "FileStreamHttpResult", HttpResults + "PhysicalFileHttpResult", HttpResults + "VirtualFileHttpResult",
        Mvc + "ProblemDetails", "Microsoft.AspNetCore.Http.HttpValidationProblemDetails",
    ];

    private static readonly HashSet<string> ResolvedUploads =
    [
        with(StringComparer.Ordinal),
        "System.Collections.Generic.List`1", "System.Collections.Generic.IList`1", "System.Collections.Generic.ICollection`1", "System.Collections.Generic.IEnumerable`1",
        "System.Collections.Generic.IReadOnlyList`1", "System.Collections.Generic.IReadOnlyCollection`1",
    ];

    // LaunchPad.NodaTime and LaunchPad.Spatial resolve the metadata of the types of their libraries at run time, from the converters in the options.
    private static readonly string[] ResolvedNamespaces = ["NodaTime", "NetTopologySuite", "System.Net.ServerSentEvents"];

    /// <summary>Whether a result states its value's type: <c>Ok&lt;T&gt;</c>, but not <c>JsonHttpResult&lt;T&gt;</c>.</summary>
    public static bool IsTypedResult(INamedTypeSymbol result) => TypedResults.ContainsKey(result.MetadataName());

    /// <summary>Whether a result is one of several: <c>Results&lt;Ok&lt;T&gt;, NotFound&gt;</c>.</summary>
    public static bool IsResults(INamedTypeSymbol result) => result.MetadataName().StartsWith(HttpResults + "Results`", StringComparison.Ordinal);

    /// <summary>
    ///     Whether ASP.NET Core or one of LaunchPad's packages may have the metadata of a type, without a context a compilation could read. A type of
    ///     one of Microsoft's assemblies counts, since those keep their contexts to themselves (<c>AccessTokenResponse</c>).
    /// </summary>
    public static bool HasOwnMetadata(ITypeSymbol type)
    {
        var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        var ns = value.ContainingNamespace?.ToDisplayString() ?? "";
        return IsResolved(value)
         || ResolvedNamespaces.Any(n => ns == n || ns.StartsWith(n + ".", StringComparison.Ordinal))
         || ( value is INamedTypeSymbol { ContainingAssembly: { Identity.IsStrongName: true } assembly } && assembly.Name.StartsWith("Microsoft.", StringComparison.Ordinal) )
         // HttpValidationProblemDetails.Errors
         || value.FullyQualified() == "global::System.Collections.Generic.IDictionary<string, string[]>";
    }

    /// <summary>Whether MVC takes a class for a controller, as its <c>ControllerFeatureProvider</c> does.</summary>
    public static bool IsController(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false, IsGenericType: false, ContainingType: null, DeclaredAccessibility: Accessibility.Public }
     && !HasAttribute(type, Mvc + "NonControllerAttribute")
     && ( type.Name.EndsWith("Controller", StringComparison.OrdinalIgnoreCase) || HasAttribute(type, Mvc + "ControllerAttribute") );

    /// <summary>
    ///     The hand-written actions of a controller an OpenAPI document lists, the ones it inherits included: those of a base class that is a
    ///     controller of this project itself are that controller's to report.
    /// </summary>
    public static IEnumerable<IMethodSymbol> Actions(INamedTypeSymbol controller, CancellationToken cancellationToken)
    {
        var overridden = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        for (var type = controller; type is { SpecialType: SpecialType.None }; type = type.BaseType)
        {
            foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
            {
                if (method.OverriddenMethod is { } hidden) overridden.Add(hidden.OriginalDefinition);
                if (overridden.Contains(method.OriginalDefinition)) continue;
                if (method is not { MethodKind: MethodKind.Ordinary, IsStatic: false, IsAbstract: false, IsGenericMethod: false, DeclaredAccessibility: Accessibility.Public }) continue;
                var attributes = Attributes(method).ToArray();
                // An OpenAPI document leaves an action without an HTTP method out.
                if (!attributes.Any(a => Implements(a.AttributeClass, Mvc + "Routing.IActionHttpMethodProvider"))) continue;
                if (attributes.Any(a => IsOrInherits(a.AttributeClass, Mvc + "NonActionAttribute"))) continue;
                if (!IsListed(controller, attributes) || IsGenerated(method, cancellationToken)) continue;
                if (!Same(type, controller) && Same(type.ContainingAssembly, controller.ContainingAssembly) && IsController(type) && IsListed(type, attributes)) continue;
                yield return method;
            }
        }
    }

    /// <summary>The types of <paramref name="action" /> that need metadata, in the order they are read: the body first.</summary>
    public static IEnumerable<ActionType> Read(INamedTypeSymbol controller, IMethodSymbol action, CancellationToken cancellationToken)
    {
        // What a base class declares is reported on the controller that inherits it: the type argument that makes the difference is there.
        var own = Same(action.ContainingType, controller);
        var inherited = controller.Locations.FirstOrDefault(l => l.IsInSource) ?? Location.None;
        if (Body(controller, action) is { } body && Unwrap(body.Type) is { } bodyType)
        {
            yield return new(bodyType, ParameterLocation(body));
        }

        foreach (var parameter in action.Parameters)
        {
            foreach (var upload in Uploads(parameter)) yield return new(upload, ParameterLocation(parameter));
        }

        var returns = own ? Syntax<MethodDeclarationSyntax>(action, cancellationToken)?.ReturnType.GetLocation() ?? inherited : inherited;
        foreach (var response in Responses(controller, action, returns, inherited, cancellationToken))
        {
            if (Unwrap(response.Type) is { } responseType) yield return new(responseType, response.Location);
        }

        Location ParameterLocation(IParameterSymbol parameter) =>
            own ? Syntax<ParameterSyntax>(parameter, cancellationToken)?.Type?.GetLocation() ?? inherited : inherited;
    }

    // The collections of uploads an action reads from a form, by itself or in the class the form is bound to, that LaunchPad has no metadata for.
    private static IEnumerable<ITypeSymbol> Uploads(IParameterSymbol parameter)
    {
        var types = parameter.GetAttributes().Any(a => IsOrInherits(a.AttributeClass, Mvc + "FromFormAttribute"))
            ? InferredBody.Properties(parameter.Type).Select(p => p.Type).Prepend(parameter.Type)
            : [parameter.Type];
        return types.Where(t => t.AllInterfaces.Any(i => i.Is("System.Collections.Generic.IEnumerable`1") && i.TypeArguments[0].Is(FormFile)))
                    .Select(Unwrap)
                    .OfType<ITypeSymbol>();
    }

    // Visible in a document: what [ApiExplorerSettings] of the action or else of the controller says, or that the controller is an API controller.
    private static bool IsListed(INamedTypeSymbol controller, IEnumerable<AttributeData> actionAttributes) =>
        IsVisible(actionAttributes) ?? IsVisible(Attributes(controller)) ?? IsApiController(controller);

    private static bool? IsVisible(IEnumerable<AttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeClass.Is(Mvc + "ApiExplorerSettingsAttribute")) return Named(attribute, "IgnoreApi")?.Value is not true;
            // An attribute of the application's own decides at run time.
            if (Implements(attribute.AttributeClass, Mvc + "ApiExplorer.IApiDescriptionVisibilityProvider")) return false;
        }

        return null;
    }

    private static bool IsApiController(INamedTypeSymbol controller) =>
        Attributes(controller).Concat(controller.ContainingAssembly.GetAttributes()).Any(a => Implements(a.AttributeClass, Mvc + "Infrastructure.IApiBehaviorMetadata"));

    private static IEnumerable<Response> Responses(INamedTypeSymbol controller, IMethodSymbol action, Location returns, Location inherited, CancellationToken cancellationToken)
    {
        var declared = Returned(action.ReturnType);
        var known = new List<Response>();
        var claimed = new HashSet<int>();
        var errorType = ErrorType(controller, action);
        // The attributes of the action win over the controller's, for each status.
        foreach (var level in new[] { (Attributes: Attributes(action), Own: Same(action.ContainingType, controller)), (Attributes: Attributes(controller), Own: true) })
        {
            var statuses = new HashSet<int>();
            foreach (var attribute in level.Attributes)
            {
                if (attribute.AttributeClass is not { } attributeClass || !DescribesResponse(attributeClass)) continue;
                // An attribute of the application's own: what it says, only the running application knows.
                if (Declared(attribute, attributeClass, LocationOf(attribute, controller, level.Own, inherited, cancellationToken)) is not { } response)
                {
                    foreach (var before in known) yield return before;
                    yield break;
                }

                if (response is { Status: Ok, Type: null } && attributeClass.Is(Produces)) continue;
                if (claimed.Contains(response.Status)) continue;
                statuses.Add(response.Status);
                known.Add(
                    response.Type is { } ? response
                    : response.Status is Ok or 201 && declared is { SpecialType: not SpecialType.System_Void } ? new(response.Status, declared, returns)
                    : response.Status is DefaultResponse or >= 400 and < 500 ? response with { Type = errorType }
                    : response
                );
            }

            claimed.UnionWith(statuses);
        }

        foreach (var response in known) yield return response;
        foreach (var (status, type) in Typed(action.ReturnType))
        {
            if (!claimed.Contains(status)) yield return new(status, type, returns);
        }

        // An action that says nothing else answers 200 with what it returns. An API convention may say something else for it.
        if (claimed.Count == 0 && declared is { } && !HasConvention(controller, action)) yield return new(Ok, declared, returns);
    }

    private static bool DescribesResponse(INamedTypeSymbol attribute) =>
        Implements(attribute, Mvc + "ApiExplorer.IApiResponseMetadataProvider") || Implements(attribute, "Microsoft.AspNetCore.Http.Metadata.IProducesResponseTypeMetadata");

    private static Response? Declared(AttributeData attribute, INamedTypeSymbol attributeClass, Location location)
    {
        if (!attributeClass.Is(ProducesResponseType) && !attributeClass.Is(ProducesResponseTypeOf) && !attributeClass.Is(ProducesDefaultResponseType) && !attributeClass.Is(Produces)) return null;
        var type = attributeClass.IsGenericType ? attributeClass.TypeArguments[0] : null;
        var status = attributeClass.Is(ProducesDefaultResponseType) ? DefaultResponse : Ok;
        foreach (var argument in attribute.ConstructorArguments)
        {
            if (argument is { Kind: TypedConstantKind.Type, Value: ITypeSymbol typeArgument }) type = typeArgument;
            else if (argument is { Kind: TypedConstantKind.Primitive, Value: int statusArgument }) status = statusArgument;
        }

        if (Named(attribute, "Type")?.Value is ITypeSymbol named) type = named;
        if (Named(attribute, "StatusCode")?.Value is int namedStatus) status = namedStatus;
        // typeof(void) says the response has no body, except for 200 and 201, where ASP.NET Core takes it for "not said".
        return new(status, type is { SpecialType: SpecialType.System_Void } && status is Ok or 201 ? null : type, location);
    }

    // [ProducesErrorResponseType], which an API controller answers its errors with where the attribute of a status names no type; without one it is
    // ProblemDetails, which LaunchPad's own contexts declare.
    private static ITypeSymbol? ErrorType(INamedTypeSymbol controller, IMethodSymbol action)
    {
        if (!IsApiController(controller)) return null;
        var attribute = AttributesInScope(controller, action).FirstOrDefault(a => a.AttributeClass.Is(ProducesErrorResponseType));
        return attribute is { ConstructorArguments: [{ Value: ITypeSymbol type }] } ? type : null;
    }

    private static bool HasConvention(INamedTypeSymbol controller, IMethodSymbol action) =>
        AttributesInScope(controller, action).Any(a => a.AttributeClass.Is(Mvc + "ApiConventionMethodAttribute") || a.AttributeClass.Is(Mvc + "ApiConventionTypeAttribute"));

    // The type an action says it returns: nothing for an IActionResult, which says nothing.
    private static ITypeSymbol? Returned(ITypeSymbol returnType)
    {
        var type = Awaited(returnType);
        return type is null || IsOrImplements(type, ActionResult) || IsOrImplements(type, MinimalApiResult)
            ? null
            : type is INamedTypeSymbol { TypeArguments: [var value] } && type.Is(Mvc + "ActionResult`1") ? value : type;
    }

    private static ITypeSymbol? Awaited(ITypeSymbol type) =>
        type.Is("System.Threading.Tasks.Task") || type.Is("System.Threading.Tasks.ValueTask") ? null
        : type is INamedTypeSymbol { TypeArguments: [var result] } && ( type.Is("System.Threading.Tasks.Task`1") || type.Is("System.Threading.Tasks.ValueTask`1") ) ? result
        : type;

    // Typed results (Ok<T>, Results<Ok<T>, NotFound>) describe themselves.
    private static IEnumerable<(int Status, ITypeSymbol Type)> Typed(ITypeSymbol returnType)
    {
        if (Awaited(returnType) is not INamedTypeSymbol { IsGenericType: true } type) yield break;
        var name = type.MetadataName();
        if (TypedResults.TryGetValue(name, out var status)) yield return (status, type.TypeArguments[0]);
        if (!name.StartsWith(HttpResults + "Results`", StringComparison.Ordinal)) yield break;
        foreach (var result in type.TypeArguments.SelectMany(Typed)) yield return result;
    }

    // The parameter the body is read into: the one that says [FromBody] or, in an API controller, the only one ASP.NET Core can only read from it.
    private static IParameterSymbol? Body(INamedTypeSymbol controller, IMethodSymbol action)
    {
        if (action.Parameters.FirstOrDefault(p => p.GetAttributes().Any(a => IsOrInherits(a.AttributeClass, Mvc + "FromBodyAttribute"))) is { } explicitBody) return explicitBody;
        // A complex type a GET takes without saying where from is more likely a service.
        return !IsApiController(controller) || !Attributes(action).Any(HasBody)
            ? null
            : action.Parameters.Where(p => !p.GetAttributes().Any(HasBindingSource) && InferredBody.Is(p.Type)).Take(2).ToArray() is [var inferred] ? inferred : null;
    }

    private static bool HasBody(AttributeData attribute) =>
        Implements(attribute.AttributeClass, Mvc + "Routing.IActionHttpMethodProvider")
     && !IsOrInherits(attribute.AttributeClass, Mvc + "HttpGetAttribute")
     && !IsOrInherits(attribute.AttributeClass, Mvc + "HttpHeadAttribute");

    private static bool HasBindingSource(AttributeData attribute) =>
        Implements(attribute.AttributeClass, Mvc + "ModelBinding.IBindingSourceMetadata")
     || Implements(attribute.AttributeClass, Mvc + "ModelBinding.IBinderTypeProviderMetadata")
     || IsOrInherits(attribute.AttributeClass, "Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute");

    // The type a document describes, or nothing where it needs none of the application's metadata.
    private static ITypeSymbol? Unwrap(ITypeSymbol? type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable) type = nullable.TypeArguments[0];
        if (type is null or IErrorTypeSymbol or ITypeParameterSymbol or IDynamicTypeSymbol or { SpecialType: SpecialType.System_Void or SpecialType.System_Object }) return null;
        var ns = type.ContainingNamespace?.ToDisplayString() ?? "";
        return ResolvedNamespaces.Any(n => ns == n || ns.StartsWith(n + ".", StringComparison.Ordinal)) || IsResolved(type)
            ? null
            : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
    }

    private static bool IsResolved(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol { Rank: 1 } array => array.ElementType.Is(FormFile),
            INamedTypeSymbol { TypeArguments: [var item] } named when item.Is(FormFile) => ResolvedUploads.Contains(named.MetadataName()),
            INamedTypeSymbol named => ResolvedTypes.Contains(named.MetadataName()),
            _ => false,
        };

    private static bool IsGenerated(IMethodSymbol method, CancellationToken cancellationToken) =>
        method.DeclaringSyntaxReferences.Any(r => r.SyntaxTree.IsGenerated(cancellationToken))
     || method.GetAttributes().Any(a => a.AttributeClass.Is("System.CodeDom.Compiler.GeneratedCodeAttribute"));

    private static T? Syntax<T>(ISymbol symbol, CancellationToken cancellationToken) where T : SyntaxNode =>
        symbol.DeclaringSyntaxReferences.Select(r => r.GetSyntax(cancellationToken)).OfType<T>().FirstOrDefault();

    private static Location LocationOf(AttributeData attribute, INamedTypeSymbol controller, bool own, Location inherited, CancellationToken cancellationToken)
    {
        return !own || attribute.ApplicationSyntaxReference is not { } reference
            ? inherited
            : controller.DeclaringSyntaxReferences.Any(d => d.SyntaxTree == reference.SyntaxTree && d.Span.Contains(reference.Span))
            ? reference.GetSyntax(cancellationToken).GetLocation()
            : inherited;
    }

    private static TypedConstant? Named(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name) return argument.Value;
        }

        return null;
    }

    private static IEnumerable<AttributeData> AttributesInScope(INamedTypeSymbol controller, IMethodSymbol action) =>
        Attributes(action).Concat(Attributes(controller)).Concat(controller.ContainingAssembly.GetAttributes());

    // A class's or a method's attributes, the inherited ones after its own.
    private static IEnumerable<AttributeData> Attributes(ISymbol symbol)
    {
        for (var current = symbol; current is { }; current = current is IMethodSymbol method ? method.OverriddenMethod : ( current as INamedTypeSymbol )?.BaseType)
        {
            foreach (var attribute in current.GetAttributes()) yield return attribute;
        }
    }

    private static bool HasAttribute(INamedTypeSymbol type, string metadataName) => Attributes(type).Any(a => IsOrInherits(a.AttributeClass, metadataName));

    private static bool Implements(ITypeSymbol? type, string metadataName) => type is { } && type.AllInterfaces.Any(i => i.Is(metadataName));

    private static bool IsOrImplements(ITypeSymbol type, string metadataName) => type.Is(metadataName) || Implements(type, metadataName);

    private static bool IsOrInherits(ITypeSymbol? type, string metadataName) => type is { } && ( type.Is(metadataName) || type.InheritsFrom(metadataName) );

    private static bool Same(ISymbol? left, ISymbol? right) => SymbolEqualityComparer.Default.Equals(left, right);

    /// <summary>
    ///     Whether an API controller's parameter can only come from the body. ASP.NET Core takes every complex type that isn't a registered service
    ///     for one; which are registered only the running application knows, so this takes only what JSON could create: a type with a public
    ///     constructor whose parameters are all properties of it (a record), or without parameters and with a property to set.
    /// </summary>
    internal static class InferredBody
    {
        private const string Json = "System.Text.Json.Serialization.";

        public static bool Is(ITypeSymbol type) =>
            type switch
            {
                IArrayTypeSymbol array => IsItem(array.ElementType),
                INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable => Is(nullable.TypeArguments[0]),
                INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface, SpecialType: SpecialType.None } named =>
                    IsFramework(named)
                        ? IsCollection(named) && named.TypeArguments.Length > 0 && named.TypeArguments.All(IsItem)
                        : !IsParsed(named) && !IsBoundByAttributes(named) && IsCreatedFromJson(named),
                _ => false,
            };

        private static bool IsItem(ITypeSymbol type) => type.TypeKind == TypeKind.Enum || type.SpecialType != SpecialType.None || Is(type) || type is INamedTypeSymbol named && IsParsed(named);

        // A route or query value: MVC converts it from a string.
        private static bool IsParsed(INamedTypeSymbol type) =>
            type.AllInterfaces.Any(i => i.Is("System.IParsable`1"))
         || DeclaredPrimitives.IsParsable(type)
         || Attributes(type).Any(a => a.AttributeClass.Is("System.ComponentModel.TypeConverterAttribute"))
         || type.GetMembers("TryParse").OfType<IMethodSymbol>().Any(m => m is { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Parameters: [{ Type.SpecialType: SpecialType.System_String }, ..] });

        private static bool IsBoundByAttributes(INamedTypeSymbol type) =>
            Attributes(type).Any(HasBindingSource) || Properties(type).Any(p => p.GetAttributes().Any(HasBindingSource));

        private static bool IsCreatedFromJson(INamedTypeSymbol type)
        {
            if (type.GetAttributes().Any(a => a.AttributeClass.Is(Json + "JsonConverterAttribute") || a.AttributeClass.Is(Json + "JsonPolymorphicAttribute") || a.AttributeClass.Is(Json + "JsonDerivedTypeAttribute"))) return true;
            if (type.IsAbstract || type.TypeKind == TypeKind.Interface) return false;
            // A DbContext, say, has properties to set too.
            for (var current = type.BaseType; current is { SpecialType: SpecialType.None }; current = current.BaseType)
            {
                if (IsFramework(current)) return IsCollection(current);
            }

            var constructors = type.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public).ToArray();
            if (constructors.Any(c => c.GetAttributes().Any(a => a.AttributeClass.Is(Json + "JsonConstructorAttribute")))) return true;
            var properties = Properties(type).ToArray();
            return constructors.Any(c => c.Parameters.IsEmpty)
                ? properties.Any(p => p.SetMethod is { DeclaredAccessibility: Accessibility.Public })
                : constructors is [var only] && IsPositional(only, properties);
        }

        private static bool IsPositional(IMethodSymbol constructor, IPropertySymbol[] properties) =>
            constructor.Parameters.All(p => properties.Any(property => string.Equals(property.Name, p.Name, StringComparison.OrdinalIgnoreCase)));

        public static IEnumerable<IPropertySymbol> Properties(ITypeSymbol type)
        {
            for (var current = type as INamedTypeSymbol; current is { SpecialType: SpecialType.None }; current = current.BaseType)
            {
                foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
                {
                    if (property is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public }) yield return property;
                }
            }
        }

        private static bool IsCollection(INamedTypeSymbol type) => type.SpecialType != SpecialType.System_String && IsOrImplements(type, "System.Collections.IEnumerable");

        private static bool IsFramework(INamedTypeSymbol type) =>
            type.ContainingNamespace?.ToDisplayString() is { } ns
         && ( ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal) || ns.StartsWith("Microsoft.", StringComparison.Ordinal) );
    }
}
