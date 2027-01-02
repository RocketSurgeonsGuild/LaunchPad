using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Controllers;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.MinimalApi;

/// <summary>
///     The types the HTTP JSON options need metadata for to serve the handler of a hand-written Minimal API endpoint, its body and its response, and
///     to describe it: a form it maps to an object.
/// </summary>
/// <remarks>
///     It follows ASP.NET Core's <c>RequestDelegateFactory</c>, as far as the source tells. Where only the running application knows (whether a
///     parameter is a service, what an <c>IResult</c> writes), the handler is taken not to need the type.
/// </remarks>
internal static class EndpointHandler
{
    private const string Metadata = "Microsoft.AspNetCore.Http.Metadata.";
    private const string Result = "Microsoft.AspNetCore.Http.IResult";
    private const string AsParameters = "Microsoft.AspNetCore.Http.AsParametersAttribute";
    private const string FromKeyedServices = "Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute";
    private const string FormFile = "Microsoft.AspNetCore.Http.IFormFile";

    // What ASP.NET Core reads from the body as it is, or from the form.
    private static readonly string[] RawBodies = ["System.IO.Stream", "System.IO.Pipelines.PipeReader"];
    private static readonly string[] Forms = [FormFile, "Microsoft.AspNetCore.Http.IFormFileCollection", "Microsoft.AspNetCore.Http.IFormCollection"];

    // The attributes that say where a parameter comes from, other than the body.
    private static readonly string[] OtherSources = [Metadata + "IFromRouteMetadata", Metadata + "IFromQueryMetadata", Metadata + "IFromHeaderMetadata", Metadata + "IFromServiceMetadata"];

    // The methods an endpoint takes no body for unless a parameter says so ([FromBody]): a handler that would infer one can't be built.
    private static readonly HashSet<string> MethodsWithoutBody = [with(StringComparer.OrdinalIgnoreCase), "GET", "DELETE", "HEAD", "OPTIONS", "TRACE", "CONNECT"];

    /// <summary>A type of a handler and where to report it.</summary>
    /// <param name="Type">The type, exactly as ASP.NET Core asks for its metadata.</param>
    /// <param name="Location">The place in the call that maps the endpoint.</param>
    /// <param name="FailsWhenBuilt">
    ///     Whether ASP.NET Core asks when it builds the endpoint, which it does for every endpoint of the application together, rather than when the
    ///     endpoint writes a typed result.
    /// </param>
    /// <param name="IsBody">Whether the handler reads the type, rather than returns it.</param>
    /// <param name="IsForm">
    ///     Whether ASP.NET Core maps a form to the type, which takes no metadata: only an OpenAPI document asks for it. LaunchPad describes every
    ///     other parameter that isn't JSON itself.
    /// </param>
    public readonly record struct HandlerType(ITypeSymbol Type, Location Location, bool FailsWhenBuilt, bool IsBody, bool IsForm);

    /// <summary>
    ///     The lambda or the method a call hands to <c>MapGet</c> and the like, or nothing: another call, a <c>RequestDelegate</c> (which writes its
    ///     response itself) or a delegate the source doesn't show.
    /// </summary>
    public static IMethodSymbol? Find(IInvocationOperation call, out IOperation? handler)
    {
        handler = null;
        if (!call.TargetMethod.ContainingType.Is("Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions")) return null;
        handler = call.Arguments.FirstOrDefault(a => a.Parameter?.Type.SpecialType == SpecialType.System_Delegate)?.Value;
        while (true)
        {
            switch (handler)
            {
                case IConversionOperation { OperatorMethod: null } conversion:
                    handler = conversion.Operand;
                    continue;
                case IDelegateCreationOperation creation:
                    handler = creation.Target;
                    continue;
                case IParenthesizedOperation parenthesized:
                    handler = parenthesized.Operand;
                    continue;
                case IAnonymousFunctionOperation lambda:
                    return lambda.Symbol;
                // An extension method is bound to its first argument, which isn't a parameter of the endpoint.
                case IMethodReferenceOperation { Method: { ReducedFrom: null, IsExtensionMethod: false } method }:
                    return method;
                default:
                    return null;
            }
        }
    }

    /// <summary>The types <paramref name="method" /> needs metadata for, the body first and the forms last.</summary>
    /// <param name="call">The call that maps the endpoint.</param>
    /// <param name="handler">The handler in that call.</param>
    /// <param name="method">The method the handler runs.</param>
    /// <param name="isRegistered">Whether the project registers a type as a service.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static IEnumerable<HandlerType> Read(IInvocationOperation call, IOperation handler, IMethodSymbol method, Func<ITypeSymbol, bool> isRegistered, CancellationToken cancellationToken)
    {
        var lambda = handler.Syntax as LambdaExpressionSyntax;
        // What a method group reads and writes is declared elsewhere, maybe in another assembly.
        var fallback = lambda is null ? handler.Syntax.GetLocation() : MethodName(call);
        var forms = new List<(IParameterSymbol Parameter, ITypeSymbol Type)>();
        if (Body(method, InfersBody(call), isRegistered, forms) is var (parameter, bodyType) && Needed(bodyType) is { } body)
        {
            yield return new(body, TypeOf(parameter), true, true, false);
        }

        var returns = ( lambda as ParenthesizedLambdaExpressionSyntax )?.ReturnType?.GetLocation() ?? fallback;
        foreach (var (type, failsWhenBuilt) in Responses(Awaited(method.ReturnType)))
        {
            if (Needed(type) is { } response) yield return new(response, returns, failsWhenBuilt, false, false);
        }

        foreach (var (mapped, type) in forms)
        {
            if (Needed(type) is { } form) yield return new(form, TypeOf(mapped), false, false, true);
        }

        Location TypeOf(IParameterSymbol parameter)
        {
            var declared = lambda is null ? null : parameter.DeclaringSyntaxReferences.Select(r => r.GetSyntax(cancellationToken)).OfType<ParameterSyntax>().FirstOrDefault()?.Type;
            return declared?.GetLocation() ?? fallback;
        }
    }

    /// <summary>Whether an OpenAPI document can list the endpoint: ASP.NET Core leaves out one that is mapped for no HTTP method in particular.</summary>
    public static bool CanBeDescribed(IInvocationOperation call) => call.TargetMethod.Name is not ( "Map" or "MapFallback" );

    /// <summary>The endpoint as its source maps it: <c>MapGet("/status")</c>.</summary>
    public static string Name(IInvocationOperation call) =>
        call.Arguments.FirstOrDefault(a => a.Parameter?.Name == "pattern")?.Value.ConstantValue is { HasValue: true, Value: string pattern }
            ? $"{call.TargetMethod.Name}(\"{pattern}\")"
            : call.TargetMethod.Name;

    /// <summary>
    ///     Whether a type is a stream, which System.Text.Json never writes, whatever a context says. The metadata LaunchPad has of one is for the
    ///     OpenAPI documents only.
    /// </summary>
    public static bool IsStream(ITypeSymbol type) => RawBodies.Any(raw => type.Is(raw) || type.InheritsFrom(raw));

    private static Location MethodName(IInvocationOperation call) =>
        call.Syntax is InvocationExpressionSyntax { Expression: var expression }
            ? ( expression is MemberAccessExpressionSyntax member ? member.Name : expression ).GetLocation()
            : call.Syntax.GetLocation();

    // What ASP.NET Core awaits: nothing for a Task or a ValueTask, and for an awaitable of another kind.
    private static ITypeSymbol? Awaited(ITypeSymbol type) =>
        type.Is("System.Threading.Tasks.Task") || type.Is("System.Threading.Tasks.ValueTask") ? null
        : type is INamedTypeSymbol { TypeArguments: [var result] } && ( type.Is("System.Threading.Tasks.Task`1") || type.Is("System.Threading.Tasks.ValueTask`1") ) ? result
        : type.GetMembers("GetAwaiter").IsEmpty ? type
        : null;

    private static IEnumerable<(ITypeSymbol Type, bool FailsWhenBuilt)> Responses(ITypeSymbol? type)
    {
        if (type is null or { SpecialType: SpecialType.System_Void or SpecialType.System_String }) yield break;
        // An MVC result isn't one here: ASP.NET Core's own ASP0004 reports it.
        if (Implements(type, "Microsoft.AspNetCore.Mvc.IActionResult")) yield break;
        if (!Implements(type, Result))
        {
            yield return (type, true);
            yield break;
        }

        // A result writes itself. The typed ones name what they write; TypedResults.Json may have been given metadata of its own.
        if (type is not INamedTypeSymbol { IsGenericType: true } result) yield break;
        if (ControllerActionTypes.IsTypedResult(result))
        {
            // Server-sent events write text and bytes as they are.
            var isEvent = result.Name == "ServerSentEventsResult";
            if (!isEvent || result.TypeArguments[0] is not ( { SpecialType: SpecialType.System_String } or IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Byte } ))
            {
                yield return (result.TypeArguments[0], false);
            }
        }
        else if (ControllerActionTypes.IsResults(result))
        {
            foreach (var response in result.TypeArguments.SelectMany(Responses)) yield return response;
        }
    }

    // The one parameter that is read from the body: the one that says so, or else the only one that can be nothing else. Those a form is mapped to
    // are added to the forms.
    private static (IParameterSymbol Parameter, ITypeSymbol Type)? Body(IMethodSymbol method, bool infersBody, Func<ITypeSymbol, bool> isRegistered, List<(IParameterSymbol, ITypeSymbol)> forms)
    {
        var bodies = new List<(IParameterSymbol, ITypeSymbol)>();
        var inferred = new List<(IParameterSymbol, ITypeSymbol)>();
        var readsForm = false;
        foreach (var parameter in method.Parameters)
        {
            if (parameter.GetAttributes().Any(a => a.AttributeClass.Is(AsParameters)) && !HasSource(parameter.GetAttributes()))
            {
                foreach (var (type, attributes) in Members(parameter.Type)) Bind(parameter, type, attributes, true);
            }
            else
            {
                Bind(parameter, parameter.Type, parameter.GetAttributes(), false);
            }
        }

        // Two bodies, or a body and a form, are an endpoint ASP.NET Core can't build whatever a context declares.
        return bodies is [var body] ? body
            : bodies.Count == 0 && !readsForm && infersBody && inferred is [var only] ? only
            : null;

        void Bind(IParameterSymbol parameter, ITypeSymbol type, IEnumerable<AttributeData> attributes, bool isMember)
        {
            // In the order ASP.NET Core asks.
            foreach (var attribute in OtherSources)
            {
                if (attributes.Any(a => Implements(a.AttributeClass, attribute))) return;
            }

            if (attributes.Any(a => Implements(a.AttributeClass, Metadata + "IFromBodyMetadata")))
            {
                if (!RawBodies.Any(type.Is)) bodies.Add((parameter, type));
                return;
            }

            var isFromForm = attributes.Any(a => Implements(a.AttributeClass, Metadata + "IFromFormMetadata"));
            if (isFromForm || Forms.Any(type.Is))
            {
                readsForm = true;
                // ASP.NET Core can't build an endpoint that maps a form to a member of an [AsParameters] type, whatever a context declares.
                if (isFromForm && !isMember && !IsParsed(type)) forms.Add((parameter, type));
                return;
            }

            if (attributes.Any(a => a.AttributeClass is { } c && ( c.Is(FromKeyedServices) || c.InheritsFrom(FromKeyedServices) ))) return;
            if (IsInferredBody(type) && !isRegistered(type)) inferred.Add((parameter, type));
        }
    }

    private static bool HasSource(IEnumerable<AttributeData> attributes) =>
        attributes.Any(a => a.AttributeClass is { } c && c.AllInterfaces.Any(i => i.Name.StartsWith("IFrom", StringComparison.Ordinal) && i.Is(Metadata + i.Name)));

    // What [AsParameters] binds: the parameters of the only public constructor, each with the attributes of its property too, or else the
    // properties that can be set.
    private static IEnumerable<(ITypeSymbol Type, IEnumerable<AttributeData> Attributes)> Members(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { IsAbstract: false } named) return [];
        var properties = ControllerActionTypes.InferredBody.Properties(named).ToArray();
        // A struct always has a constructor without parameters, which reflection doesn't list.
        var constructors = named.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public && !( named.IsValueType && c.IsImplicitlyDeclared && c.Parameters.IsEmpty )).ToArray();
        return constructors is [{ Parameters.IsEmpty: false } only]
            ? only.Parameters.Select(p => (p.Type, p.GetAttributes().Concat(properties.FirstOrDefault(property => string.Equals(property.Name, p.Name, StringComparison.OrdinalIgnoreCase))?.GetAttributes() ?? [])))
            : properties.Where(p => p.SetMethod is { DeclaredAccessibility: Accessibility.Public }).Select(p => (p.Type, (IEnumerable<AttributeData>)p.GetAttributes()));
    }

    /// <summary>
    ///     Whether ASP.NET Core can only read a parameter that says nothing from the body, and it isn't a service by the looks of it. ASP.NET Core
    ///     takes for the body what binds itself in no other way (<c>TryParse</c>, <c>BindAsync</c>) and isn't a registered service.
    /// </summary>
    private static bool IsInferredBody(ITypeSymbol type)
    {
        var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        // The service provider makes an IEnumerable<T> of any T.
        return value.OriginalDefinition.SpecialType != SpecialType.System_Collections_Generic_IEnumerable_T && !BindsItself(value) && ControllerActionTypes.InferredBody.Is(value) && IsData(value, 0);
    }

    private static bool BindsItself(ITypeSymbol type) =>
        ParsesItself(type) || type.AllInterfaces.Any(i => i.Is("Microsoft.AspNetCore.Http.IBindableFromHttpContext`1")) || HasMethod(type, "BindAsync");

    private static bool ParsesItself(ITypeSymbol type) => type.AllInterfaces.Any(i => i.Is("System.IParsable`1")) || HasMethod(type, "TryParse") || DeclaredPrimitives.IsParsable(type);

    // Any method of the name counts: ASP.NET Core refuses to build an endpoint for one it can't use.
    private static bool HasMethod(ITypeSymbol type, string name)
    {
        if (type.AllInterfaces.Any(IsDeclaredBy)) return true;
        for (var current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            if (IsDeclaredBy(current)) return true;
        }

        return false;

        bool IsDeclaredBy(ITypeSymbol declaring) => declaring.GetMembers(name).Any(m => m is IMethodSymbol { DeclaredAccessibility: Accessibility.Public });
    }

    // Whether ASP.NET Core parses a parameter from the values of one field of a form, rather than maps the form to it.
    private static bool IsParsed(ITypeSymbol type)
    {
        return IsValue(type) || type.Is("Microsoft.Extensions.Primitives.StringValues") || type is IArrayTypeSymbol { ElementType: var item } && IsValue(item);

        static bool IsValue(ITypeSymbol type)
        {
            var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
            return value.SpecialType == SpecialType.System_String || value.TypeKind == TypeKind.Enum || value.Is("System.Uri") || ParsesItself(value);
        }
    }

    // A class whose constructor takes an interface, a client or a function is a service, even one JSON could name the properties of: a record
    // RocketStore(IClock Clock).
    private static bool IsData(ITypeSymbol type, int depth)
    {
        switch (type)
        {
            case { IsValueType: true } or { SpecialType: SpecialType.System_String or SpecialType.System_Object }:
                return true;
            case IArrayTypeSymbol array:
                return IsData(array.ElementType, depth + 1);
            case INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface } named:
                if (named.GetAttributes().Any(a => a.AttributeClass?.ContainingNamespace?.ToDisplayString() == "Specular")) return false;
                if (named.SpecialType != SpecialType.None || named.AllInterfaces.Any(i => i.SpecialType == SpecialType.System_Collections_IEnumerable)) return named.TypeArguments.All(a => IsData(a, depth + 1));
                var ns = named.ContainingNamespace?.ToDisplayString() ?? "";
                if (ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal) || ns.StartsWith("Microsoft.", StringComparison.Ordinal)) return ns.StartsWith("System.Text.Json", StringComparison.Ordinal) || BindsItself(named) || named.Is("System.Uri");
                if (named.TypeKind == TypeKind.Interface) return depth > 0 && named.GetAttributes().Any(a => a.AttributeClass?.Name is "JsonPolymorphicAttribute" or "JsonDerivedTypeAttribute" or "JsonConverterAttribute");
                var constructors = named.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public).ToArray();
                return depth > 3 || constructors.Length == 0 || constructors.Any(c => c.Parameters.All(p => IsData(p.Type, depth + 1)));
            default:
                return false;
        }
    }

    // The type itself, with the ? of a value type: Reading? has metadata of its own. Nothing where the source doesn't name a type, or something
    // other than a context has its metadata.
    private static ITypeSymbol? Needed(ITypeSymbol type) =>
        type.SpecialType == SpecialType.System_Object || type.IsRefLikeType || !IsKnown(type) || ( !IsStream(type) && ControllerActionTypes.HasOwnMetadata(type) ) ? null : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

    // The names of a tuple's elements aren't part of its type, but they are of its name.
    private static bool IsKnown(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => IsKnown(array.ElementType),
            INamedTypeSymbol { IsTupleType: true } tuple when tuple.TupleElements.Any(e => e.IsExplicitlyNamedTupleElement) => false,
            INamedTypeSymbol { TypeKind: not TypeKind.Error } named => named.TypeArguments.All(IsKnown) && ( named.ContainingType is null || IsKnown(named.ContainingType) ),
            _ => false,
        };

    // Whether ASP.NET Core takes a parameter of a complex type for the body, for the HTTP methods of the endpoint. All of them do where the call
    // names none.
    private static bool InfersBody(IInvocationOperation call)
    {
        switch (call.TargetMethod.Name)
        {
            case "MapPost" or "MapPut" or "MapPatch" or "Map" or "MapFallback":
                return true;
            case "MapMethods":
                var methods = call.Arguments.FirstOrDefault(a => a.Parameter?.Name == "httpMethods")?.Value.DescendantsAndSelf().ToArray() ?? [];
                var names = new List<string>();
                foreach (var operation in methods)
                {
                    switch (operation)
                    {
                        case { ConstantValue: { HasValue: true, Value: string name } }:
                            names.Add(name);
                            break;
                        case IFieldReferenceOperation { Field: { ContainingType: var type, Name: var field } } when type.Is("Microsoft.AspNetCore.Http.HttpMethods"):
                            names.Add(field);
                            break;
                        // The size of the array, the array and its elements.
                        case ILiteralOperation or IConversionOperation or IArrayCreationOperation or IArrayInitializerOperation or ICollectionExpressionOperation:
                            break;
                        default:
                            return false;
                    }
                }

                return names.Count > 0 && !names.Any(MethodsWithoutBody.Contains);
            default:
                return false;
        }
    }

    private static bool Implements(ITypeSymbol? type, string metadataName) => type is { } && ( type.Is(metadataName) || type.AllInterfaces.Any(i => i.Is(metadataName)) );
}
