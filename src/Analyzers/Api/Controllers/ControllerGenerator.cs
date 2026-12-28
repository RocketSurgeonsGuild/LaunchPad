using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Controllers;

/// <summary>
///     Generates an MVC action for every operation a controller host lists, and fills in what the host doesn't declare: <c>[ApiController]</c>,
///     <c>[Route("{RoutePrefix}/{Group}")]</c> and the <c>ControllerBase</c> base class.
/// </summary>
/// <remarks>
///     <para>
///         Actions return MVC results (<c>OkObjectResult</c>, <c>CreatedResult</c>, …), so responses go through MVC's formatters and JSON options
///         like a hand-written controller's, and each action carries <c>[ProducesResponseType]</c> for ApiExplorer and OpenAPI.
///     </para>
///     <para>
///         The mediator is resolved inside the action rather than taken as a parameter: some senders are internal to the project,
///         and a public action can't take an internal parameter type.
///     </para>
/// </remarks>
[Generator]
public sealed class ControllerGenerator : IIncrementalGenerator
{
    private const string Mvc = "global::Microsoft.AspNetCore.Mvc";
    private const string Ct = "__cancellationToken";
    private const string Generated = "global::Rocket.Surgery.LaunchPad.Api.Generated.Mvc";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hosts = HostPipeline.Hosts(context, HostKind.Controller);
        context.RegisterSourceOutput(hosts, static (output, models) => Emit(output, models));
    }

    private static void Emit(SourceProductionContext output, EquatableArray<HostModel> hosts)
    {
        // The helpers use the transport's library, so only a project with a host of this kind gets them.
        if (!hosts.IsEmpty) output.AddSource("Rocket.Surgery.LaunchPad.Api.Generated.ControllerHelpers.g.cs", ControllerHelpers.Replace("/*EntityTagHelpers*/", ServerEmit.ResponseHeaderHelpers));
        if (hosts.Any(h => h.HasOpenApi)) output.AddSource("Rocket.Surgery.LaunchPad.Api.Generated.ControllerOpenApi.g.cs", OpenApiEmit.Helpers(Generated.Replace("global::", ""), true));
        if (ServerEmit.WritesVersionHeaders(hosts)) output.AddSource("Rocket.Surgery.LaunchPad.Api.Generated.ControllerVersionHeaders.g.cs", ServerEmit.VersionHeaderHelpers(Generated));
        var groupVersions = ServerEmit.GroupVersions(hosts);
        // Endpoint names are global to an application: an operation listed on two hosts gets its host noun in front.
        var duplicateNames = hosts.SelectMany(h => h.Operations.Select(o => o.EndpointName)).GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var hintNames = new HintNames();
        foreach (var host in hosts)
        {
            foreach (var diagnostic in host.Diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic());
            if (host.Profile is null) continue;
            ServerEmit.ReportUnmappedVersions(output, host);
            ServerEmit.ReportDeprecatedWithoutVersioning(output, host);
            output.AddSource(hintNames.Add(host.FullyQualifiedName, ".Controller.g.cs"), Write(host, host.Profile, duplicateNames, groupVersions, output));
        }

        foreach (var (Key, Items) in hosts.SelectMany(h => h.Operations.Select(o => (Host: h, Operation: o)))
                                       .GroupBy(x => (x.Operation.Verb, Route: "/" + x.Host.Route(x.Operation).ToLowerInvariant()))
                                       .Where(g => g.Select(x => x.Host.Name).Distinct().Count() > 1)
                                       .Select(g => (g.Key, Items: g.ToArray())))
        {
            var items = Items;
            output.ReportDiagnostic(
                DiagnosticInfo.Create(ApiDiagnostics.DuplicateRoute, items[1].Operation.Location, ServerEmit.Verb(Key.Verb), Key.Route, items[0].Host.Name, items[1].Host.Name)
                              .ToDiagnostic()
            );
        }
    }

    private static string Write(
        HostModel host,
        ProfileModel profile,
        HashSet<string> duplicateNames,
        IReadOnlyDictionary<string, IReadOnlyList<string>> groupVersions,
        SourceProductionContext output
    )
    {
        var actions = new List<CodeMember>(ServerEmit.VersionsMember(host, groupVersions));
        foreach (var operation in host.Operations)
        {
            if (ServerDispatch.ServiceType(profile, operation) is not { } service)
            {
                output.ReportDiagnostic(
                    DiagnosticInfo.Create(ApiDiagnostics.FeatureSkipped, operation.Location, operation.Name, host.Name, $"the {profile.Name} profile cannot dispatch {ServerEmit.KindName(operation.Kind)} operations")
                                  .ToDiagnostic()
                );
                continue;
            }

            actions.Add(Action(host, profile, operation, service, duplicateNames.Contains(operation.EndpointName), groupVersions));
            // The action's OpenAPI transformer, a nested type its [ApiOpenApi<T>] convention names.
            if (OpenApiEmit.NeedsTransformer(host, operation))
            {
                actions.Add(
                    Class(
                        $"__{operation.Name}OpenApi",
                        Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.SealedKeyword),
                        [OpenApiEmit.Transformer(operation, "TransformAsync", Generated, Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword), false)],
                        Type($"{Generated}.IApiOpenApiTransformer")
                    )
                );
            }
        }

        // What the host declares stays; the rest is added: [ApiController], [Route], the ControllerBase base.
        var attributes = new List<CodeAttribute>();
        if (!host.DeclaresApiController) attributes.Add(Attribute($"{Mvc}.ApiController"));
        if (host.DeclaredRoute is null) attributes.Add(Attribute($"{Mvc}.Route", Arg(Literal(host.BaseRoute))));
        attributes.Add(Attribute("global::Microsoft.AspNetCore.Http.Tags", Arg(Literal(Naming.HostNoun(host.Name)))));
        // Every version the actions are served under; an action with one of its own maps to it (Asp.Versioning.Mvc).
        if (host.UsesAspVersioning) attributes.AddRange(ServerEmit.Versions(host).Select(v => Attribute("global::Asp.Versioning.ApiVersion", Arg(Literal(v)))));
        // Asp.Versioning.Mvc gives every controller without a version its default one; a host whose versions are in the path is left to routing.
        else if (host.HasApiVersioning && host.HasVersionSegments) attributes.Add(Attribute("global::Asp.Versioning.ApiVersionNeutral"));
        attributes.Add(GeneratedCode("Rocket.Surgery.LaunchPad.Api.Controllers", typeof(ControllerGenerator).Assembly.GetName().Version));
        var controller = Class(host.Name, Modifiers(Accessibility(host.Accessibility), SyntaxKind.PartialKeyword), actions, host.DeclaresBaseType ? [] : [Type($"{Mvc}.ControllerBase")])
           .WithAttributeLists(attributes);
        return Render(host.Namespace, [controller]).AllowObsolete(host);
    }

    private static CodeMethod Action(
        HostModel host,
        ProfileModel profile,
        OperationModel operation,
        string service,
        bool prefixName,
        IReadOnlyDictionary<string, IReadOnlyList<string>> groupVersions
    )
    {
        var send = ServerDispatch.Send(profile, operation, Id("__request"), Id(Ct));
        // A stream is returned synchronously unless producing it awaits (Keryx's Stream never does).
        var isAsync = operation.Kind != RequestKind.Stream || send.Awaited;
        var result = operation.Kind is RequestKind.Unary or RequestKind.Infer ? Generic($"{Mvc}.ActionResult", Type(operation.ResponseTypeNotNull!)) : Type($"{Mvc}.IActionResult");
        var modifiers = isAsync ? Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.AsyncKeyword) : Modifiers(SyntaxKind.PublicKeyword);

        // The version headers go first, so every answer of the action carries them: an error case and a stream as well.
        var body = ServerEmit.VersionHeaders(host, operation, groupVersions, Generated, Id("HttpContext"))
                  .Concat(EntityTagChecks(operation))
                  .Concat(ServerEmit.BuildRequest(operation, Generated))
                             .Append(Var(ServerDispatch.SenderParameter, GetRequiredService(Type(service), Member(Id("HttpContext"), "RequestServices"))))
                             .Concat(DispatchAndResult(profile, operation, send));
        var name = prefixName ? Naming.HostNoun(host.Name) + operation.EndpointName : operation.EndpointName;
        return Method(modifiers, isAsync ? Task(result) : result, operation.Name, Parameters(ServerEmit.Parameters(operation, null, Ct).Select(p => p.Parameter)), body)
              .WithAttributeLists(ActionAttributes(host, operation, name))
              .Summary($"Handles <c>{ServerEmit.Verb(operation.Verb)} /{Xml(host.Route(operation))}</c> by sending <see cref=\"{Cref(operation.RequestType)}\" />.");
    }

    // A required entity tag that isn't there (no header, or *) is a 428 Precondition Required, as problem details. An entity tag that doesn't
    // convert to its member's type is a 400 with ValidationProblemDetails, as MVC answers a value it can't bind.
    private static IEnumerable<CodeStatement> EntityTagChecks(OperationModel operation)
    {
        foreach (var member in operation.Members)
        {
            if (ServerEmit.EntityTagMissing(member, Generated) is { } missing)
            {
                yield return If(
                    missing,
                    Block(
                        Return(
                            Invoke(
                                Id("Problem"),
                                Literal(ServerEmit.EntityTagMissingDetail(member)),
                                Null,
                                Literal(ServerEmit.PreconditionRequired),
                                Literal(ServerEmit.PreconditionRequiredTitle),
                                Null
                            )
                        )
                    )
                );
            }

            if (ServerEmit.EntityTagConverts(member, Generated) is not { } converts) continue;
            yield return If(
                Not(converts),
                Block(
                    Statement(
                        Invoke(
                            Member(Id("ModelState"), "AddModelError"),
                            Literal(member.WireName),
                            Literal($"The value of the {member.WireName} header is not an entity tag of this resource.")
                        )
                    ),
                    Return(Invoke(Id("ValidationProblem"), Id("ModelState")))
                )
            );
        }
    }

    private static IEnumerable<CodeAttribute> ActionAttributes(HostModel host, OperationModel operation, string name)
    {
        // A version in the path makes the action's route absolute (/api/v2/rockets/{id}), which MVC doesn't combine with the controller's.
        yield return Attribute($"{Mvc}.Http{operation.Verb}", Arg(Literal(host.VersionSegment(operation) is { } ? "/" + host.Route(operation) : operation.Route.Trim('/'))));
        yield return Attribute("global::Microsoft.AspNetCore.Routing.EndpointName", Arg(Literal(name)));
        // The OpenAPI document of the operation's audience and version lists it by its group name.
        yield return Attribute($"{Mvc}.ApiExplorerSettings", Arg("GroupName", Literal(host.DocumentName(operation))));
        if (operation.Summary is { } summary) yield return Attribute("global::Microsoft.AspNetCore.Http.EndpointSummary", Arg(Literal(summary)));
        if (operation.HttpDescription is { } description) yield return Attribute("global::Microsoft.AspNetCore.Http.EndpointDescription", Arg(Literal(description)));
        if (operation.Tags.Length > 0) yield return Attribute("global::Microsoft.AspNetCore.Http.Tags", [.. operation.Tags.Select(t => Arg(Literal(t)))]);
        foreach (var policy in operation.Policies) yield return Attribute(Authorize, Arg("Policy", Literal(policy)));
        if (operation.Roles.Length > 0 || operation.AuthenticationSchemes.Length > 0)
        {
            var settings = new List<CodeAttributeArgument>();
            if (operation.Roles.Length > 0) settings.Add(Arg("Roles", Literal(string.Join(",", operation.Roles))));
            if (operation.AuthenticationSchemes.Length > 0) settings.Add(Arg("AuthenticationSchemes", Literal(string.Join(",", operation.AuthenticationSchemes))));
            yield return Attribute(Authorize, [.. settings]);
        }

        if (operation.AllowAnonymous) yield return Attribute("global::Microsoft.AspNetCore.Authorization.AllowAnonymous");
        // A required entity tag of a request with a body is a non-nullable member MVC would validate as missing from the body: its key is the
        // member's name, or its JSON name when the application validates with System.Text.Json's names.
        if (operation.HasBody && operation.Members.Where(m => m.IsRequiredEntityTag).ToArray() is { Length: > 0 } required)
        {
            yield return Attribute(
                $"{Generated}.IfMatchHeader",
                [.. required.SelectMany(m => new[] { m.Name, Naming.CamelCase(m.Name) }).Distinct(StringComparer.Ordinal).Select(key => Arg(Literal(key)))]
            );
        }

        if (host.UsesAspVersioning && ServerEmit.Version(host, operation) is { } version) yield return Attribute("global::Asp.Versioning.MapToApiVersion", Arg(Literal(version)));
        foreach (var produces in Produces(operation)) yield return produces;
        if (!host.HasOpenApi) yield break;
        // Marks the action as generated, so LaunchPad's OpenAPI filters for hand-written endpoints leave it to its own transformer.
        yield return GeneratedCode(OpenApiEmit.MarkerTool, typeof(ControllerGenerator).Assembly.GetName().Version);
        if (OpenApiEmit.NeedsTransformer(host, operation)) yield return Attribute($"{Generated}.ApiOpenApi<__{operation.Name}OpenApi>");
    }

    // [ProducesResponseType] for every status the action can answer, so ApiExplorer describes it without reading the body.
    private static IEnumerable<CodeAttribute> Produces(OperationModel operation)
    {
        switch (operation.Kind)
        {
            case RequestKind.Stream:
                yield return ProducesResponseType(AsyncEnumerable(Type(operation.ResponseTypeNotNull!)), 200, "application/x-ndjson");
                break;
            case RequestKind.Void:
                yield return ProducesResponseType(null, 204, null);
                break;
            case RequestKind.Unary:
            case RequestKind.Infer:
                yield return ProducesResponseType(Type(operation.ResponseTypeNotNull!), operation.SuccessStatusCode, "application/json");
                if (operation.ResponseNullable) yield return ProducesResponseType(null, 404, null);
                break;
            default:
                break;
        }

        // [ApiController] answers 400 with ValidationProblemDetails when a value can't be bound.
        var binds = operation.HasBody || operation.Members.Any(m => m.Source is BindingSource.Route or BindingSource.Query or BindingSource.Header);
        if (binds) yield return ProducesResponseType(Type($"{Mvc}.ValidationProblemDetails"), 400, "application/problem+json");

        // A required entity tag that isn't there answers 428.
        if (ServerEmit.RequiresEntityTag(operation)) yield return ProducesResponseType(Type($"{Mvc}.ProblemDetails"), ServerEmit.PreconditionRequired, "application/problem+json");

        // A union's error cases answer ProblemDetails.
        foreach (var status in operation.Union?.Errors.Select(e => e.StatusCode).Distinct().Where(s => s != 400 || !binds) ?? [])
        {
            yield return ProducesResponseType(Type($"{Mvc}.ProblemDetails"), status, "application/problem+json");
        }

        // An operation that requires authorization can be challenged (401) or forbidden (403); the authorization middleware answers without a body.
        foreach (var status in OpenApiEmit.AuthorizationStatuses(operation))
        {
            yield return ProducesResponseType(null, status, null);
        }
    }

    private static CodeAttribute ProducesResponseType(CodeType? type, int status, string? contentType)
    {
        var arguments = new List<CodeAttributeArgument>();
        if (type is { }) arguments.Add(Arg(TypeOf(type)));
        arguments.Add(Arg(Literal(status)));
        if (contentType is { }) arguments.Add(Arg(Literal(contentType)));
        return Attribute($"{Mvc}.ProducesResponseType", [.. arguments]);
    }

    private static IEnumerable<CodeStatement> DispatchAndResult(ProfileModel profile, OperationModel operation, (CodeExpression Call, bool Awaited) send)
    {
        if (operation is { Union: { }, Kind: RequestKind.Stream })
        {
            // Each item is mapped to its value or its problem; the result streams values and ends with the first problem.
            var item = Generic($"{Generated}.ApiStreamItem", Type(operation.ResponseTypeNotNull!));
            var map = StaticLambda("__item",
                                        Block(
                                            ServerEmit.UnionResult(
                                                operation,
                                                value => [Return(Invoke(Member(item, "Of"), value ?? NullForgiving(Default)))],
                                                (error, value) =>
                                                [
                                                    Return(
                                                        Invoke(
                                                            Member(item, "Error"),
                                                            Invoke(Member($"{Generated}.ApiProblems", "Details"), new CodeExpression[] { Literal(error.StatusCode), Literal(error.Name) }.Concat(ServerEmit.ErrorMembers(error, value)))
                                                        )
                                                    ),
                                                ],
                                                operation.ResponseNullable ? () => [Return(Invoke(Member(item, "Of"), NullForgiving(Default)))] : null,
                                                "__item"
                                            )
                                        )
                                    );
            yield return Return(New(Generic($"{Generated}.NdjsonUnionResult", Type(operation.StreamItemType!), Type(operation.ResponseTypeNotNull!)), ServerDispatch.Stream(send), map));
            yield break;
        }

        if (operation.Union is { })
        {
            yield return Var("__response", Await(send.Call));
            foreach (var statement in ServerEmit.UnionResult(
                         operation,
                         value => value is null ? [Return(New(Type($"{Mvc}.NoContentResult")))] : [.. Answer(operation, value, Success(operation, value, value))],
                         (error, value) => [Return(Invoke(Member($"{Generated}.ApiProblems", "Problem"), new CodeExpression[] { Literal(error.StatusCode), Literal(error.Name) }.Concat(ServerEmit.ErrorMembers(error, value))))],
                         operation.ResponseNullable ? () => [Return(New(Type($"{Mvc}.NotFoundResult")))] : null
                     ))
            {
                yield return statement;
            }

            yield break;
        }

        switch (operation.Kind)
        {
            case RequestKind.Stream:
                yield return Return(New(Generic($"{Generated}.NdjsonResult", Type(operation.ResponseTypeNotNull!)), ServerDispatch.Stream(send)));
                yield break;
            case RequestKind.Void:
                yield return Statement(Await(send.Call));
                yield return Return(New(Type($"{Mvc}.NoContentResult")));
                yield break;
            case RequestKind.Unary:
            case RequestKind.Infer:
            default:
                break;
        }

        yield return Var("__response", Await(send.Call));
        var value = operation.ResponseIsNullableValueType ? Member(Id("__response"), "Value") : Id("__response");
        var success = Success(operation, value, Id("__response"));
        if (operation is { ResponseNullable: true } && ( operation.ETagMember is { } || operation.RetryAfterMember is { } || operation.Paging != PageKind.None ))
        {
            yield return If(IsNull(Id("__response")), Block(Return(New(Type($"{Mvc}.NotFoundResult")))));
            foreach (var statement in Answer(operation, value, success)) yield return statement;
            yield break;
        }

        if (operation.ResponseNullable)
        {
            yield return Return(Conditional(IsNull(Id("__response")), New(Type($"{Mvc}.NotFoundResult")), success));
            yield break;
        }

        foreach (var statement in Answer(operation, value, success)) yield return statement;
    }

    // A successful answer: the response's headers, a 304 for a conditional GET whose If-None-Match is current, else the success result.
    private static IEnumerable<CodeStatement> Answer(OperationModel operation, CodeExpression value, CodeExpression success)
    {
        foreach (var statement in SetHeaders(operation, value)) yield return statement;
        if (operation.IsConditionalGet)
        {
            var response = Member(Id("HttpContext"), "Response");
            yield return Statement(Invoke(Member($"{Generated}.ApiFormat", "SetRevalidate"), response));
            yield return If(
                Invoke(Member($"{Generated}.ApiFormat", "IsNotModified"), Member(Id("HttpContext"), "Request"), response),
                Block(Return(New(Type($"{Mvc}.StatusCodeResult"), Literal(304))))
            );
        }

        yield return Return(success);
    }

    // Sends the response's [ETag] member as the ETag header, its [RetryAfter] member as the Retry-After header and a page's Link header.
    private static IEnumerable<CodeStatement> SetHeaders(OperationModel operation, CodeExpression value)
    {
        if (operation.ETagMember is { } etag) yield return Statement(Invoke(Member($"{Generated}.ApiFormat", "SetETag"), Member(Id("HttpContext"), "Response"), Member(value, etag)));
        if (operation.RetryAfterMember is { } retryAfter) yield return Statement(Invoke(Member($"{Generated}.ApiFormat", "SetRetryAfter"), Member(Id("HttpContext"), "Response"), Member(value, retryAfter)));
        foreach (var link in ServerEmit.SetPageLinks(operation, $"{Generated}.ApiFormat", Id("HttpContext"), value)) yield return link;
    }

    private static CodeExpression Success(OperationModel operation, CodeExpression value, CodeExpression response) => operation.SuccessStatusCode switch
    {
        201 when operation.CreatedLocationRoute is { } route => New(Type($"{Mvc}.CreatedResult"), ServerEmit.LocationSyntax(route, operation, Generated, response), value),
        201 => New(Type($"{Mvc}.ObjectResult"), [value], [("StatusCode", Literal(201))]),
        202 when operation.CreatedLocationRoute is { } route => New(Type($"{Mvc}.AcceptedResult"), ServerEmit.LocationSyntax(route, operation, Generated, response), value),
        202 => New(Type($"{Mvc}.AcceptedResult"), Cast(Type("string?"), Null), value),
        _ => New(Type($"{Mvc}.OkObjectResult"), value),
    };

    private const string Authorize = "global::Microsoft.AspNetCore.Authorization.Authorize";

    private const string ControllerHelpers = """
// <auto-generated/>
#nullable enable
#pragma warning disable
namespace Rocket.Surgery.LaunchPad.Api.Generated.Mvc
{
    /// <summary>Formats a route value: invariant culture, enums by name, booleans in lowercase.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiFormat
    {
        public static string Value(object? value) => value switch
        {
            null => "",
            bool b => b ? "true" : "false",
            global::System.Enum e => e.ToString(),
            global::System.IFormattable f => f.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };

/*EntityTagHelpers*/    }

    /// <summary>
    ///     Keeps the <c>[IfMatch]</c> members of a request's body out of MVC's validation of the body: they come from the <c>If-Match</c>
    ///     header, which the action applies after binding, so a required one would otherwise be answered 400 before the action answers 428.
    ///     It runs before <c>[ApiController]</c>'s check of the model state.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    [global::System.AttributeUsage(global::System.AttributeTargets.Method)]
    internal sealed class IfMatchHeaderAttribute(params string[] keys)
        : global::System.Attribute, global::Microsoft.AspNetCore.Mvc.Filters.IActionFilter, global::Microsoft.AspNetCore.Mvc.Filters.IOrderedFilter
    {
        // ModelStateInvalidFilter's order is -2000.
        public int Order => -3000;

        public void OnActionExecuting(global::Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            foreach (var key in keys) context.ModelState.Remove(key);
        }

        public void OnActionExecuted(global::Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext context) { }
    }

    /// <summary>
    ///     Answers an error case of a union response: ProblemDetails with the case's status, its name in the <c>case</c> extension and its members
    ///     as extensions (<c>name, value</c> pairs); a case with problem data fills detail, title, type and instance from it, written through MVC's formatters.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiProblems
    {
        // ObjectResult writes a ProblemDetails value as application/problem+json.
        public static global::Microsoft.AspNetCore.Mvc.ObjectResult Problem(int status, string caseName, params object?[] members) =>
            new global::Microsoft.AspNetCore.Mvc.ObjectResult(Details(status, caseName, members)) { StatusCode = status };

        public static global::Microsoft.AspNetCore.Mvc.ProblemDetails Details(int status, string caseName, params object?[] members)
        {
            var problem = new global::Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Status = status,
                Title = global::Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status),
            };
            problem.Extensions["case"] = caseName;
            for (var i = 0; i + 1 < members.Length; i += 2)
            {
                // A case with problem data (Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData) passes it under reserved keys.
                switch ((string)members[i]!)
                {
                    case "$detail": problem.Detail = members[i + 1] as string; break;
                    case "$title": problem.Title = members[i + 1] as string ?? problem.Title; break;
                    case "$type": problem.Type = members[i + 1] as string; break;
                    case "$instance": problem.Instance = members[i + 1] as string; break;
                    case "$properties":
                        foreach (var property in members[i + 1] as global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<string, object?>> ?? [])
                        {
                            problem.Extensions[property.Key] = property.Value;
                        }

                        break;
                    default: problem.Extensions[(string)members[i]!] = members[i + 1]; break;
                }
            }

            return problem;
        }
    }

    /// <summary>One item of a stream of unions: its value case, or its error case as a problem.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal readonly struct ApiStreamItem<T>
    {
        private ApiStreamItem(T value, global::Microsoft.AspNetCore.Mvc.ProblemDetails? problem)
        {
            Value = value;
            Problem = problem;
        }

        public T Value { get; }

        public global::Microsoft.AspNetCore.Mvc.ProblemDetails? Problem { get; }

        public static ApiStreamItem<T> Of(T value) => new(value, null);

        public static ApiStreamItem<T> Error(global::Microsoft.AspNetCore.Mvc.ProblemDetails problem) => new(default!, problem);
    }

    /// <summary>
    ///     Writes a stream of unions as newline-delimited JSON with MVC's JSON options: each value case as a line, flushed per item. The first
    ///     error case ends the stream: before anything was written it answers its status as ProblemDetails; afterwards it is the last line.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal sealed class NdjsonUnionResult<TItem, T> : global::Microsoft.AspNetCore.Mvc.IActionResult
    {
        private static readonly byte[] NewLine = { (byte)'\n' };
        private readonly global::System.Collections.Generic.IAsyncEnumerable<TItem> _items;
        private readonly global::System.Func<TItem, ApiStreamItem<T>> _map;

        public NdjsonUnionResult(global::System.Collections.Generic.IAsyncEnumerable<TItem> items, global::System.Func<TItem, ApiStreamItem<T>> map)
        {
            _items = items;
            _map = map;
        }

        public async global::System.Threading.Tasks.Task ExecuteResultAsync(global::Microsoft.AspNetCore.Mvc.ActionContext context)
        {
            var httpContext = context.HttpContext;
            var options = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
                         .GetRequiredService<global::Microsoft.Extensions.Options.IOptions<global::Microsoft.AspNetCore.Mvc.JsonOptions>>(httpContext.RequestServices)
                         .Value.JsonSerializerOptions;
            var typeInfo = (global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
            var cancellationToken = httpContext.RequestAborted;
            var body = httpContext.Response.Body;
            var started = false;
            await foreach (var item in global::System.Threading.Tasks.TaskAsyncEnumerableExtensions.WithCancellation(_items, cancellationToken).ConfigureAwait(false))
            {
                var mapped = _map(item);
                if (mapped.Problem is { } problem)
                {
                    if (!started)
                    {
                        await new global::Microsoft.AspNetCore.Mvc.ObjectResult(problem) { StatusCode = problem.Status }.ExecuteResultAsync(context).ConfigureAwait(false);
                        return;
                    }

                    var problemInfo = (global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<global::Microsoft.AspNetCore.Mvc.ProblemDetails>)options.GetTypeInfo(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails));
                    await global::System.Text.Json.JsonSerializer.SerializeAsync(body, problem, problemInfo, cancellationToken).ConfigureAwait(false);
                    await body.WriteAsync(NewLine, cancellationToken).ConfigureAwait(false);
                    await body.FlushAsync(cancellationToken).ConfigureAwait(false);
                    return;
                }

                if (!started)
                {
                    httpContext.Response.ContentType = "application/x-ndjson";
                    started = true;
                }

                await global::System.Text.Json.JsonSerializer.SerializeAsync(body, mapped.Value, typeInfo, cancellationToken).ConfigureAwait(false);
                await body.WriteAsync(NewLine, cancellationToken).ConfigureAwait(false);
                await body.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            if (!started) httpContext.Response.ContentType = "application/x-ndjson";
        }
    }

    /// <summary>Writes a stream operation as newline-delimited JSON with MVC's JSON options, flushing after every item.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal sealed class NdjsonResult<T> : global::Microsoft.AspNetCore.Mvc.IActionResult
    {
        private static readonly byte[] NewLine = { (byte)'\n' };
        private readonly global::System.Collections.Generic.IAsyncEnumerable<T> _items;

        public NdjsonResult(global::System.Collections.Generic.IAsyncEnumerable<T> items) => _items = items;

        public async global::System.Threading.Tasks.Task ExecuteResultAsync(global::Microsoft.AspNetCore.Mvc.ActionContext context)
        {
            var httpContext = context.HttpContext;
            var options = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
                         .GetRequiredService<global::Microsoft.Extensions.Options.IOptions<global::Microsoft.AspNetCore.Mvc.JsonOptions>>(httpContext.RequestServices)
                         .Value.JsonSerializerOptions;
            var typeInfo = (global::System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
            var cancellationToken = httpContext.RequestAborted;
            httpContext.Response.ContentType = "application/x-ndjson";
            var body = httpContext.Response.Body;
            await foreach (var item in global::System.Threading.Tasks.TaskAsyncEnumerableExtensions.WithCancellation(_items, cancellationToken).ConfigureAwait(false))
            {
                await global::System.Text.Json.JsonSerializer.SerializeAsync(body, item, typeInfo, cancellationToken).ConfigureAwait(false);
                await body.WriteAsync(NewLine, cancellationToken).ConfigureAwait(false);
                await body.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
""";
}
