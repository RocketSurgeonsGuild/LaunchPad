using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Http;

/// <summary>
///     The OpenAPI operation transformers the HTTP generators emit for each operation, when the server references Microsoft.AspNetCore.OpenApi.
/// </summary>
/// <remarks>
///     <para>
///         What ASP.NET Core can't learn from endpoint metadata is written into the operation when the document is built: each union error
///         case's schema (a <c>oneOf</c> per status, keyed on the <c>case</c> member, ADR-0006), the <c>Location</c> header of a 201 or of the 202 of a <c>[Starts&lt;T&gt;]</c> response, the <c>Retry-After</c> header of a
///         response with a <c>[RetryAfter]</c> member, the <c>Link</c> header of a page, the <c>ETag</c> header of a response with an <c>[ETag]</c> member, <c>deprecated</c> for an <c>[Obsolete]</c> request and the dates of a <c>[Deprecated]</c> one, the
///         <c>WWW-Authenticate</c> header of a 401, the scopes of the request's access rules, and the validation rules of the request, read at compile time. Everything else
///         (operation id, summary, remarks, tags, statuses) is endpoint metadata the generators already add.
///     </para>
///     <para>
///         A transformer is registered on its endpoint: a Minimal API endpoint calls <c>AddOpenApiOperationTransformer</c> in <c>Map{Host}()</c>,
///         a controller action carries a convention attribute that adds the same metadata to its selectors. The application registers nothing,
///         and nothing reads types or attributes by reflection when the document is built.
///     </para>
/// </remarks>
internal static class OpenApiEmit
{
    /// <summary>The type whose presence says the server references Microsoft.AspNetCore.OpenApi.</summary>
    public const string TransformerContext = "Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext";

    /// <summary>The tool name every generated HTTP endpoint carries as <c>GeneratedCodeAttribute</c> metadata, so hand-written OpenAPI filters skip it.</summary>
    public const string MarkerTool = "Rocket.Surgery.LaunchPad.Api";

    /// <summary>What a request that breaks its rules is answered with, where its response has no case for that.</summary>
    public const string ThrownFailures = "Rocket.Surgery.LaunchPad.Validation.AspNetCore.ValidationFailedProblemDetails";

    private const string Manifest = "Rocket.Surgery.LaunchPad.Validation.ValidationManifest";
    private const string Operation = "operation";
    private const string Context = "context";
    private const string Ct = "cancellationToken";

    private static readonly int[] ChallengeStatuses = [401, 403];

    /// <summary>
    ///     The statuses an operation that requires authorization, or whose request has an access rule, answers besides its own: 401 and 403,
    ///     unless a union case already does. An access rule answers them with problem details, and ASP.NET Core's authorization without a body.
    /// </summary>
    public static IEnumerable<int> AuthorizationStatuses(HttpOperation operation) =>
        operation.RequiresAuthorization || operation.HasAccessRules
            ? ChallengeStatuses.Where(s => operation.Union?.Errors.All(e => e.StatusCode != s) ?? true)
            : [];

    // A 401 of the endpoint names the schemes in WWW-Authenticate; one of the mediator alone doesn't.
    private static bool Challenges(HttpOperation operation) => operation.RequiresAuthorization || operation.GuardsEndpoint;

    // The sets of scopes of which a caller needs one, an empty one where being signed in is all the rules publish, and none where the endpoint is open
    // to anyone. Null where nothing here says so: [AllowAnonymousRequest] doesn't open the endpoint, for which the application may ask for a sign-in.
    private static IReadOnlyList<IReadOnlyList<string>>? Access(HttpOperation operation)
    {
        if (!operation.HasAccessRules) return operation.AllowAnonymous ? [] : null;
        var alternatives = ScopeAlternatives.Of(operation.AccessRules).Alternatives;
        return alternatives.IsEmpty ? [[]] : [.. alternatives];
    }

    /// <summary>Whether the operation's document needs anything the metadata can't say.</summary>
    public static bool NeedsTransformer(HttpHost host, HttpOperation operation) =>
        host.HasOpenApi
     && ( operation.CreatedLocationRoute is { }
         || operation.ETagMember is { }
         || operation.IsDeprecated
         || operation.RetryAfterMember is { }
         || HttpEmit.RequiresEntityTag(operation)
         || operation.Paging != PageKind.None
         || Challenges(operation)
         || Access(operation) is { }
         || CaseStatuses(operation).Any()
         || operation.Members.Any(m => !m.Rules.IsEmpty)
         || EnumParameters(operation).Any()
         || MayThrowFailures(host, operation)
         || DescribesRequest(operation)
         || DescribesResponse(operation) );

    // The failures of the request's rules are thrown: a stream has no response yet, and another response may have no case for them.
    private static bool MayThrowFailures(HttpHost host, HttpOperation operation) =>
        host.AnswersThrownFailures && ( operation.Kind is MediatorRequestShape.Stream || operation.Union?.Errors.Any(e => e.Name is "UnprocessableEntity" or "Problem") is not true );

    // The route, query and header members that parse to an enum: their parameters reference the enum's schema.
    private static IEnumerable<MemberModel> EnumParameters(HttpOperation operation) =>
        operation.Members.Where(m => m.ParseKind == ParseKind.Enum && m.Source is BindingSource.Route or BindingSource.Query or BindingSource.Header);

    private static bool DescribesRequest(HttpOperation operation) =>
        operation.WireSummary is { } || operation.Members.Any(m => Description(m) is { });

    // The schema of the If-Match header is text whatever its member is, so only the description can say that it takes a list.
    private static string? Description(MemberModel member) =>
        member.Source is BindingSource.Service or BindingSource.Ignored ? null
        : member.EntityTagCount == EntityTagCount.One ? member.Summary
        : $"{member.Summary ?? "The entity tags of the versions the caller read."} One or more entity tags, separated by commas.";

    // A plain response's schema: a stream is described by its items' schema elsewhere, and a void operation has none.
    private static bool DescribesResponse(HttpOperation operation) =>
        operation.Kind is MediatorRequestShape.Unary && ( operation.ResponseSummary is { } || !operation.ResponseDescriptions.IsEmpty );

    /// <summary>
    ///     The transformer's parameters: <c>(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken
    ///     cancellationToken)</c>.
    /// </summary>
    public static IReadOnlyList<CodeParameter> TransformerParameters { get; } = Parameters(
        Parameter(Type("global::Microsoft.OpenApi.OpenApiOperation"), Operation),
        Parameter(Type("global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext"), Context),
        Parameter(Type("global::System.Threading.CancellationToken"), Ct)
    );

    /// <summary>
    ///     The transformer for one operation, a static method <paramref name="name" /> returning <c>Task</c>, that calls the helpers in
    ///     <paramref name="helpers" />. <paramref name="bindsEnumJsonNames" /> says the endpoint parses an enum route, query or header value
    ///     from its JSON name as well as its C# name (the Minimal API request delegates do; MVC's model binding only takes the C# names,
    ///     ignoring case).
    /// </summary>
    public static CodeMethod Transformer(HttpHost host, HttpOperation operation, string name, string helpers, CodeModifiers modifiers, bool bindsEnumJsonNames)
    {
        var statements = new List<CodeStatement>();
        var openApi = $"{helpers}.ApiOpenApi";
        // An [Obsolete] request: the operation is deprecated. Its message is in the description, which the endpoint metadata carries.
        if (operation.IsDeprecated) statements.Add(Statement(Assign(Member(Id(Operation), "Deprecated"), True)));
        // A [Deprecated] request: its dates as x-deprecation-date and x-sunset-date, its link as the operation's external documentation.
        if (operation.DeprecatedOn is { } deprecatedOn)
        {
            statements.Add(Statement(Invoke(Member(openApi, "Deprecate"), Id(Operation), Literal(deprecatedOn), Literal(operation.SunsetOn), Literal(operation.DeprecationLink))));
        }
        var success = Literal(operation.SuccessStatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (operation.CreatedLocationRoute is { }) statements.Add(Statement(operation.StartsWork ? Invoke(Member(openApi, "Progress"), Id(Operation), success) : Invoke(Member(openApi, "Location"), Id(Operation))));
        if (operation.ETagMember is { }) statements.Add(Statement(Invoke(Member(openApi, "ETag"), Id(Operation), success)));
        if (operation.IsConditionalGet) statements.Add(Statement(Invoke(Member(openApi, "NotModified"), Id(Operation), success)));
        if (operation.RetryAfterMember is { }) statements.Add(Statement(Invoke(Member(openApi, "RetryAfter"), Id(Operation), success)));
        if (operation.Paging != PageKind.None) statements.Add(Statement(Invoke(Member(openApi, operation.Paging == PageKind.Cursor ? "CursorPageLinks" : "OffsetPageLinks"), Id(Operation), success)));
        if (Challenges(operation)) statements.Add(Statement(Invoke(Member(openApi, "Authenticate"), Id(Operation))));
        if (Access(operation) is { } access)
        {
            statements.Add(
                Statement(Invoke(Member(openApi, "Access"), [Id(Operation), NewArray(Type("string"), operation.AuthenticationSchemes.Select(scheme => (CodeExpression)Literal(scheme))), .. access.Select(scopes => NewArray(Type("string"), scopes.Select(scope => (CodeExpression)Literal(scope))))]))
            );
        }

        // A required entity tag's header is bound as optional text (the server answers 428 without it), so the document is told it's required.
        foreach (var member in operation.Members.Where(m => m.IsRequiredEntityTag))
        {
            statements.Add(Statement(Invoke(Member(Invoke(Member($"{helpers}.ApiSchemaRule", "Parameter"), Id(Operation), Literal(member.WireName)), "Required"))));
        }

        foreach (var status in CaseStatuses(operation))
        {
            var cases = Cases(operation, status, helpers);
            statements.Add(
                Statement(
                    Await(
                        Invoke(
                            Member(openApi, "Cases"),
                            Id(Operation),
                            Id(Context),
                            Literal(status),
                            NewArray(Type($"{helpers}.ApiOpenApiCase"), cases),
                            status == 400 && Binds(operation) ? True : False,
                            Id(Ct)
                        )
                    )
                )
            );
        }

        // Only the running application knows every request that has rules: they may be in another assembly.
        if (MayThrowFailures(host, operation))
        {
            statements.Add(
                Statement(
                    Await(
                        Invoke(
                            GenericMember(Name(openApi), "ThrownFailures", Type("global::" + ThrownFailures), Type("global::" + Manifest)),
                            Id(Operation),
                            Id(Context),
                            Lambda("manifest", Equal(Member(Id("manifest"), "Type"), TypeOf(Type(operation.RequestType)))),
                            Id(Ct)
                        )
                    )
                )
            );
        }

        // The XML documentation of the request, its response and their properties, where nothing described them yet.
        if (DescribesRequest(operation))
        {
            statements.Add(
                Statement(
                    Invoke(
                        Member(openApi, "DescribeRequest"),
                        Id(Operation),
                        Id(Context),
                        Literal(operation.WireSummary),
                        Descriptions(operation.Members.Where(m => Description(m) is { }).Select(m => (m.WireName, Description(m)!)))
                    )
                )
            );
        }

        if (DescribesResponse(operation))
        {
            statements.Add(
                Statement(
                    Invoke(
                        Member(openApi, "DescribeResponse"),
                        Id(Operation),
                        Id(Context),
                        Literal(operation.SuccessStatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        Literal(operation.ResponseSummary),
                        Descriptions(operation.ResponseDescriptions.Select(d => (d.WireName, d.Summary)))
                    )
                )
            );
        }

        foreach (var member in EnumParameters(operation))
        {
            var type = member.IsCollection ? $"{member.ParseType}[]" : member.ParseType!;
            statements.Add(
                Statement(
                    Await(
                        Invoke(
                            Member(openApi, "EnumParameter"),
                            Id(Operation),
                            Id(Context),
                            Literal(member.WireName),
                            TypeOf(Type(type)),
                            TypeOf(Type(member.ParseType!)),
                            bindsEnumJsonNames ? True : False,
                            Id(Ct)
                        )
                    )
                )
            );
        }

        foreach (var member in operation.Members.Where(m => !m.Rules.IsEmpty))
        {
            var target = member.Source == BindingSource.Body
                ? Invoke(Member($"{helpers}.ApiSchemaRule", "Body"), Id(Operation), Id(Context), Literal(member.WireName))
                : Invoke(Member($"{helpers}.ApiSchemaRule", "Parameter"), Id(Operation), Literal(member.WireName));
            statements.Add(Statement(member.Rules.Aggregate((CodeExpression)target, (chain, rule) => Invoke(Member(chain, rule.Method), rule.Arguments.Select(a => RuleArgument(rule, a))))));
        }

        var isAsync = CaseStatuses(operation).Any() || EnumParameters(operation).Any() || MayThrowFailures(host, operation);
        if (!isAsync) statements.Add(Return(Member("global::System.Threading.Tasks.Task", "CompletedTask")));
        return Method(isAsync ? modifiers.Add(SyntaxKind.AsyncKeyword) : modifiers, Task(), name, TransformerParameters, statements)
           .Summary($"Describes <c>{operation.Name}</c> in the OpenAPI document: what its endpoint metadata can't say.");
    }

    // The statuses whose union cases get a schema each.
    private static IEnumerable<int> CaseStatuses(HttpOperation operation) =>
        operation.Union?.Errors.Select(e => e.StatusCode).Distinct().OrderBy(s => s) ?? Enumerable.Empty<int>();

    // The endpoint answers 400 itself for a value it can't bind, with a problem that has no case.
    private static bool Binds(HttpOperation operation) =>
        operation.HasBody || operation.Members.Any(m => m.Source is BindingSource.Route or BindingSource.Query or BindingSource.Header);

    private static IEnumerable<CodeExpression> Cases(HttpOperation operation, int status, string helpers) =>
        operation.Union!.Errors.Where(e => e.StatusCode == status).Select(c => (CodeExpression)Case(c, helpers));

    // new ApiOpenApiCase("RocketNotFound", "RocketNotFoundProblem", new ApiOpenApiMember[] { new ApiOpenApiMember("id", typeof(Guid)) })
    private static CodeObjectCreation Case(UnionCaseModel errorCase, string helpers) =>
        New(
            Type($"{helpers}.ApiOpenApiCase"),
            Literal(errorCase.Name),
            Literal(( errorCase.NestedName ?? errorCase.Name ) + "Problem"),
            Literal(errorCase.Summary),
            NewArray(
                Type($"{helpers}.ApiOpenApiMember"),
                errorCase.Members.Where(m => m.Type is { }).Select(m => (CodeExpression)New(Type($"{helpers}.ApiOpenApiMember"), Literal(m.WireName), TypeOf(Type(m.Type!)), Literal(m.Summary)))
            )
        );

    // new string[] { "name", "summary", … }: pairs of a property's wire name and its description.
    private static CodeExpression Descriptions(IEnumerable<(string Name, string Summary)> descriptions) =>
        NewArray(Type("string"), descriptions.SelectMany(d => new CodeExpression[] { Literal(d.Name), Literal(d.Summary) }));

    private static CodeExpression RuleArgument(SchemaRuleModel rule, string argument) =>
        rule.Method is "MinLength" or "MaxLength" && int.TryParse(argument, out var length) ? Literal(length) : Literal(argument);

    /// <summary>
    ///     The helpers the transformers call, emitted once per transport into its own namespace (<paramref name="namespace" />), so a project with
    ///     Minimal API and controller hosts gets both without a clash. Controllers also get the convention attribute that registers an action's
    ///     transformer.
    /// </summary>
    public static string Helpers(string @namespace, bool controllers) =>
        HelpersTemplate.Replace("__NAMESPACE__", @namespace).Replace("__CONTROLLERS__", controllers ? ControllerConvention : "");

    private const string ControllerConvention = """

    /// <summary>An action's OpenAPI operation transformer, a static method the convention attribute reaches without reflection.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal interface IApiOpenApiTransformer
    {
        static abstract global::System.Threading.Tasks.Task TransformAsync(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            global::System.Threading.CancellationToken cancellationToken
        );
    }

    /// <summary>
    ///     Registers <typeparamref name="T" /> as the action's OpenAPI operation transformer: the metadata <c>AddOpenApiOperationTransformer</c>
    ///     adds to a Minimal API endpoint, added to the action's selectors, which is where MVC builds an action's endpoint metadata from.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    [global::System.AttributeUsage(global::System.AttributeTargets.Method)]
    internal sealed class ApiOpenApiAttribute<T> : global::System.Attribute, global::Microsoft.AspNetCore.Mvc.ApplicationModels.IActionModelConvention
        where T : IApiOpenApiTransformer
    {
        public void Apply(global::Microsoft.AspNetCore.Mvc.ApplicationModels.ActionModel action)
        {
            var conventions = new Conventions();
            global::Microsoft.AspNetCore.Builder.OpenApiEndpointConventionBuilderExtensions.AddOpenApiOperationTransformer(
                conventions,
                static (operation, context, cancellationToken) => T.TransformAsync(operation, context, cancellationToken)
            );
            var builder = new MetadataBuilder();
            foreach (var convention in conventions.Items)
            {
                convention(builder);
            }

            foreach (var selector in action.Selectors)
            {
                foreach (var metadata in builder.Metadata)
                {
                    selector.EndpointMetadata.Add(metadata);
                }
            }
        }

        // Collects the conventions AddOpenApiOperationTransformer adds, to run them against the metadata builder below.
        private sealed class Conventions : global::Microsoft.AspNetCore.Builder.IEndpointConventionBuilder
        {
            public global::System.Collections.Generic.List<global::System.Action<global::Microsoft.AspNetCore.Builder.EndpointBuilder>> Items { get; } = new();

            public void Add(global::System.Action<global::Microsoft.AspNetCore.Builder.EndpointBuilder> convention) => Items.Add(convention);
        }

        private sealed class MetadataBuilder : global::Microsoft.AspNetCore.Builder.EndpointBuilder
        {
            public override global::Microsoft.AspNetCore.Http.Endpoint Build() => throw new global::System.NotSupportedException();
        }
    }
""";

    private const string HelpersTemplate = """
// <auto-generated/>
#nullable enable
#pragma warning disable
namespace __NAMESPACE__
{
    /// <summary>A member of a union error case: its name in the problem details and its type.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal sealed class ApiOpenApiMember
    {
        public ApiOpenApiMember(string name, global::System.Type type, string? description)
        {
            Name = name;
            Type = type;
            Description = description;
        }

        public string Name { get; }

        public global::System.Type Type { get; }

        public string? Description { get; }
    }

    /// <summary>A union error case: its name (the <c>case</c> member), the id and description of its schema, and its members.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal sealed class ApiOpenApiCase
    {
        public ApiOpenApiCase(string name, string schemaId, string? description, ApiOpenApiMember[] members)
        {
            Name = name;
            SchemaId = schemaId;
            Description = description;
            Members = members;
        }

        public string Name { get; }

        public string SchemaId { get; }

        public string? Description { get; }

        public ApiOpenApiMember[] Members { get; }
    }

    /// <summary>What the generated OpenAPI operation transformers add to an operation.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiOpenApi
    {
        /// <summary>The <c>Location</c> header of the 201 a create operation answers.</summary>
        public static void Location(global::Microsoft.OpenApi.OpenApiOperation operation) =>
            Header(operation, "201", "Location", "The location of the created resource.", "uri");

        /// <summary>The <c>Location</c> header of the 202 an operation answers when its response is marked <c>[Starts&lt;T&gt;]</c>.</summary>
        public static void Progress(global::Microsoft.OpenApi.OpenApiOperation operation, string status) =>
            Header(operation, status, "Location", "Where to follow the progress of the accepted work.", "uri");

        /// <summary>The <c>Retry-After</c> header of a successful answer whose response has a <c>[RetryAfter]</c> member.</summary>
        public static void RetryAfter(global::Microsoft.OpenApi.OpenApiOperation operation, string status) =>
            Header(operation, status, "Retry-After", "How many seconds to wait before asking again.", null, global::Microsoft.OpenApi.JsonSchemaType.Integer);

        /// <summary>The <c>Link</c> header of a successful answer that is a <c>CursorPage&lt;T&gt;</c>.</summary>
        public static void CursorPageLinks(global::Microsoft.OpenApi.OpenApiOperation operation, string status) =>
            Header(operation, status, "Link", "RFC 8288 links to the pages around this one: rel=\"next\" to the next page, none on the last page.", null);

        /// <summary>The <c>Link</c> header of a successful answer that is an <c>OffsetPage&lt;T&gt;</c>.</summary>
        public static void OffsetPageLinks(global::Microsoft.OpenApi.OpenApiOperation operation, string status) =>
            Header(operation, status, "Link", "RFC 8288 links to the pages around this one: rel=\"first\" and rel=\"last\", and rel=\"prev\" and rel=\"next\" where there is one.", null);

        /// <summary>The <c>ETag</c> header of a successful answer whose response has an <c>[ETag]</c> member.</summary>
        public static void ETag(global::Microsoft.OpenApi.OpenApiOperation operation, string status) =>
            Header(operation, status, "ETag", "The entity tag of what the response describes: send it back as If-Match to change it only if it is still current.", null);

        /// <summary>
        ///     A conditional GET: the <c>If-None-Match</c> header, the <c>Cache-Control</c> of its answer, and the 304 without a body it answers
        ///     when <c>If-None-Match</c> matches the entity tag.
        /// </summary>
        public static void NotModified(global::Microsoft.OpenApi.OpenApiOperation operation, string status)
        {
            if (Parameter(operation, "If-None-Match") is null)
            {
                operation.Parameters ??= new global::System.Collections.Generic.List<global::Microsoft.OpenApi.IOpenApiParameter>();
                operation.Parameters.Add(
                    new global::Microsoft.OpenApi.OpenApiParameter
                    {
                        Name = "If-None-Match",
                        In = global::Microsoft.OpenApi.ParameterLocation.Header,
                        Description = "The entity tags of the responses the caller holds: one that is still current answers 304 without the body.",
                        Schema = new global::Microsoft.OpenApi.OpenApiSchema { Type = global::Microsoft.OpenApi.JsonSchemaType.String },
                    }
                );
            }

            operation.Responses ??= new global::Microsoft.OpenApi.OpenApiResponses();
            if (!operation.Responses.ContainsKey("304"))
                operation.Responses["304"] = new global::Microsoft.OpenApi.OpenApiResponse { Description = "Not Modified: the response the caller holds is still current." };
            const string cacheControl = "private, no-cache: keep the response, and ask again with If-None-Match before using it.";
            Header(operation, status, "Cache-Control", cacheControl, null);
            Header(operation, "304", "ETag", "The entity tag of the response the caller holds.", null);
            Header(operation, "304", "Cache-Control", cacheControl, null);
        }

        /// <summary>
        ///     The dates of a <c>[Deprecated]</c> request: <c>x-deprecation-date</c> and <c>x-sunset-date</c> (<c>yyyy-MM-dd</c>, midnight UTC),
        ///     and its link as the operation's <c>externalDocs</c>.
        /// </summary>
        public static void Deprecate(global::Microsoft.OpenApi.OpenApiOperation operation, string date, string? sunset, string? link)
        {
            operation.Extensions ??= new global::System.Collections.Generic.Dictionary<string, global::Microsoft.OpenApi.IOpenApiExtension>();
            operation.Extensions["x-deprecation-date"] = new global::Microsoft.OpenApi.JsonNodeExtension(global::System.Text.Json.Nodes.JsonValue.Create(date));
            if (sunset is not null) operation.Extensions["x-sunset-date"] = new global::Microsoft.OpenApi.JsonNodeExtension(global::System.Text.Json.Nodes.JsonValue.Create(sunset));
            if (link is not null && operation.ExternalDocs is null)
                operation.ExternalDocs = new global::Microsoft.OpenApi.OpenApiExternalDocs { Description = "The deprecation of this operation.", Url = new global::System.Uri(link, global::System.UriKind.RelativeOrAbsolute) };
        }

        /// <summary>The <c>WWW-Authenticate</c> header of the 401 an operation that requires authorization answers.</summary>
        public static void Authenticate(global::Microsoft.OpenApi.OpenApiOperation operation) =>
            Header(operation, "401", "WWW-Authenticate", "The authentication schemes the server accepts.", null);

        /// <summary>
        ///     Keeps the sets of scopes of which a caller needs one, for the document transformer that knows the security schemes of the whole document
        ///     (Rocket.Surgery.LaunchPad.OpenApi). An empty set is a caller who is signed in, and no set an operation anyone may call. The schemes are
        ///     the authentication schemes the operation names.
        /// </summary>
        public static void Access(global::Microsoft.OpenApi.OpenApiOperation operation, string[] schemes, params string[][] alternatives)
        {
            operation.Metadata ??= new global::System.Collections.Generic.Dictionary<string, object>();
            operation.Metadata["x-launchpad-access"] = alternatives;
            operation.Metadata["x-launchpad-schemes"] = schemes;
        }

        /// <summary>
        ///     Describes the problem details a status answers as one of its union error cases (ADR-0006): a <c>oneOf</c> of a schema per case,
        ///     each the problem details with the case's name in <c>case</c> and its members, with a discriminator on <c>case</c>. Where the
        ///     endpoint answers the status itself too (<paramref name="binds" />), with a problem that has no case, it is an <c>anyOf</c> with
        ///     that problem as the last one.
        /// </summary>
        public static async global::System.Threading.Tasks.Task Cases(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            int status,
            ApiOpenApiCase[] cases,
            bool binds,
            global::System.Threading.CancellationToken cancellationToken
        )
        {
            if (context.Document is not { } document) return;
            if (operation.Responses?.TryGetValue(status.ToString(global::System.Globalization.CultureInfo.InvariantCulture), out var value) is not true
             || value is not global::Microsoft.OpenApi.OpenApiResponse { Content: { } content })
                return;

            foreach (var media in content.Values)
            {
                if (media is not global::Microsoft.OpenApi.OpenApiMediaType mediaType || mediaType.Schema is not { } answered) continue;
                // What the endpoint answers itself may have errors of another form, which are not those of a case.
                var problem = binds
                    ? Component(document, await context.GetOrCreateSchemaAsync(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), null, cancellationToken).ConfigureAwait(false))
                    : answered;
                var oneOf = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.IOpenApiSchema>();
                var mapping = new global::System.Collections.Generic.Dictionary<string, global::Microsoft.OpenApi.OpenApiSchemaReference>(global::System.StringComparer.Ordinal);
                foreach (var errorCase in cases)
                {
                    var reference = await Case(document, context, problem, errorCase, cancellationToken).ConfigureAwait(false);
                    oneOf.Add(reference);
                    mapping[errorCase.Name] = reference;
                }

                if (binds)
                {
                    oneOf.Add(Component(document, answered));
                    mediaType.Schema = new global::Microsoft.OpenApi.OpenApiSchema { AnyOf = oneOf };
                    continue;
                }

                mediaType.Schema = new global::Microsoft.OpenApi.OpenApiSchema
                {
                    OneOf = oneOf,
                    Discriminator = new global::Microsoft.OpenApi.OpenApiDiscriminator { PropertyName = "case", Mapping = mapping },
                };
            }
        }

        /// <summary>
        ///     Describes the 422 of a request that breaks a rule and whose response has no case for that, if it has rules:
        ///     <typeparamref name="TProblem" />, beside what a 422 is already described as.
        /// </summary>
        public static async global::System.Threading.Tasks.Task ThrownFailures<TProblem, TManifest>(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            global::System.Func<TManifest, bool> isOfRequest,
            global::System.Threading.CancellationToken cancellationToken
        )
        {
            var manifests = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetServices<TManifest>(context.ApplicationServices);
            if (context.Document is not { } document || !global::System.Linq.Enumerable.Any(manifests, isOfRequest)) return;

            var problem = await context.GetOrCreateSchemaAsync(typeof(TProblem), null, cancellationToken).ConfigureAwait(false);
            foreach (var property in problem.Properties?.Values ?? [])
            {
                Elements(document, property);
            }

            var thrown = Component(document, problem);
            operation.Responses ??= new global::Microsoft.OpenApi.OpenApiResponses();
            if (operation.Responses.TryGetValue("422", out var value) && value is global::Microsoft.OpenApi.OpenApiResponse { Content: { } content })
            {
                foreach (var media in content.Values)
                {
                    if (media is not global::Microsoft.OpenApi.OpenApiMediaType { Schema: { } schema } described) continue;
                    described.Schema = new global::Microsoft.OpenApi.OpenApiSchema
                    {
                        AnyOf = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.IOpenApiSchema> { schema, thrown },
                    };
                }

                return;
            }

            operation.Responses["422"] = new global::Microsoft.OpenApi.OpenApiResponse
            {
                Description = "Unprocessable Entity",
                Content = new global::System.Collections.Generic.Dictionary<string, global::Microsoft.OpenApi.IOpenApiMediaType>(global::System.StringComparer.Ordinal)
                {
                    ["application/problem+json"] = new global::Microsoft.OpenApi.OpenApiMediaType { Schema = thrown },
                },
            };
        }

        // The case's schema, added to the document's components once: the problem details, its case name and its members.
        private static async global::System.Threading.Tasks.Task<global::Microsoft.OpenApi.OpenApiSchemaReference> Case(
            global::Microsoft.OpenApi.OpenApiDocument document,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            global::Microsoft.OpenApi.IOpenApiSchema problem,
            ApiOpenApiCase errorCase,
            global::System.Threading.CancellationToken cancellationToken
        )
        {
            if (document.Components?.Schemas?.ContainsKey(errorCase.SchemaId) is not true)
            {
                var properties = new global::System.Collections.Generic.Dictionary<string, global::Microsoft.OpenApi.IOpenApiSchema>(global::System.StringComparer.Ordinal)
                {
                    ["case"] = new global::Microsoft.OpenApi.OpenApiSchema
                    {
                        Type = global::Microsoft.OpenApi.JsonSchemaType.String,
                        Enum = new global::System.Collections.Generic.List<global::System.Text.Json.Nodes.JsonNode> { global::System.Text.Json.Nodes.JsonValue.Create(errorCase.Name)! },
                    },
                };
                foreach (var member in errorCase.Members)
                {
                    var schema = await context.GetOrCreateSchemaAsync(member.Type, null, cancellationToken).ConfigureAwait(false);
                    if (member.Description is { } memberDescription) schema.Description ??= memberDescription;
                    Elements(document, schema);
                    properties[member.Name] = schema;
                }

                var required = new global::System.Collections.Generic.HashSet<string>(global::System.StringComparer.Ordinal) { "case" };
                document.AddComponent<global::Microsoft.OpenApi.IOpenApiSchema>(
                    errorCase.SchemaId,
                    new global::Microsoft.OpenApi.OpenApiSchema
                    {
                        Description = errorCase.Description,
                        AllOf = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.IOpenApiSchema>
                        {
                            problem,
                            new global::Microsoft.OpenApi.OpenApiSchema { Type = global::Microsoft.OpenApi.JsonSchemaType.Object, Properties = properties, Required = required },
                        },
                    }
                );
            }

            return new global::Microsoft.OpenApi.OpenApiSchemaReference(errorCase.SchemaId, document);
        }

        /// <summary>
        ///     Describes an enum route, query or header parameter with the enum's own schema (<paramref name="schemaType" />: the enum, or an
        ///     array of it), the component the bodies reference, with its JSON names, rather than the inline list of C# names ASP.NET Core
        ///     writes for a value it parses. Left alone when the endpoint doesn't parse the JSON names (<paramref name="bindsJsonNames" />) and
        ///     a member of the enum has a JSON name other than its C# name in another case (<c>JsonStringEnumMemberName</c>).
        /// </summary>
        public static async global::System.Threading.Tasks.Task EnumParameter(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            string name,
            global::System.Type schemaType,
            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicFields)]
            global::System.Type enumType,
            bool bindsJsonNames,
            global::System.Threading.CancellationToken cancellationToken
        )
        {
            if (Parameter(operation, name) is not { } parameter) return;
            if (!bindsJsonNames)
            {
                foreach (var field in enumType.GetFields(global::System.Reflection.BindingFlags.Public | global::System.Reflection.BindingFlags.Static))
                {
                    if (global::System.Reflection.CustomAttributeExtensions.GetCustomAttribute<global::System.Text.Json.Serialization.JsonStringEnumMemberNameAttribute>(field) is { } jsonName
                     && !string.Equals(jsonName.Name, field.Name, global::System.StringComparison.OrdinalIgnoreCase))
                        return;
                }
            }

            var schema = await context.GetOrCreateSchemaAsync(schemaType, null, cancellationToken).ConfigureAwait(false);
            if (schema is global::Microsoft.OpenApi.OpenApiSchema { Items: { } items } array) array.Items = Component(context.Document, items);
            parameter.Schema = Component(context.Document, schema);
        }

        // What a list or a dictionary holds has a schema of its own, so a generated client has a name for it: a failure in the errors is a ValidationError.
        private static void Elements(global::Microsoft.OpenApi.OpenApiDocument document, global::Microsoft.OpenApi.IOpenApiSchema schema)
        {
            if (schema is not global::Microsoft.OpenApi.OpenApiSchema collection) return;
            if (collection.Items is { } items)
            {
                Elements(document, items);
                collection.Items = Component(document, items);
            }

            if (collection.AdditionalProperties is { } values)
            {
                Elements(document, values);
                collection.AdditionalProperties = Component(document, values);
            }
        }

        // The reference to the component a schema with a schema id is (the document's references are made after the operation
        // transformers run, for the bodies only), adding the component when nothing else did.
        private static global::Microsoft.OpenApi.IOpenApiSchema Component(global::Microsoft.OpenApi.OpenApiDocument? document, global::Microsoft.OpenApi.IOpenApiSchema schema)
        {
            if (document is null
             || schema is not global::Microsoft.OpenApi.OpenApiSchema { Metadata: { } metadata } component
             || !metadata.TryGetValue("x-schema-id", out var value)
             || value is not string { Length: > 0 } id)
                return schema;
            if (document.Components?.Schemas?.ContainsKey(id) is not true) document.AddComponent<global::Microsoft.OpenApi.IOpenApiSchema>(id, component);
            return new global::Microsoft.OpenApi.OpenApiSchemaReference(id, document);
        }

        /// <summary>
        ///     Describes the request from its XML documentation: the body's schema and its properties, and the route, query and header
        ///     parameters (<paramref name="members" /> are pairs of a wire name and its description). What is already described stays.
        /// </summary>
        public static void DescribeRequest(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            string? description,
            string[] members
        )
        {
            var body = default(global::Microsoft.OpenApi.OpenApiSchema);
            if (operation.RequestBody?.Content is { } content)
            {
                foreach (var media in content.Values)
                {
                    if (Resolve(media.Schema, context.Document) is { } schema)
                    {
                        body = schema;
                        break;
                    }
                }
            }

            if (body is { } && description is { }) body.Description ??= description;
            for (var i = 0; i + 1 < members.Length; i += 2)
            {
                if (Parameter(operation, members[i]) is { } parameter)
                    parameter.Description ??= members[i + 1];
                else if (body is { }) DescribeProperty(body, members[i], members[i + 1]);
            }
        }

        /// <summary>Describes the response <paramref name="status" /> answers from its XML documentation: its schema and its properties.</summary>
        public static void DescribeResponse(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context,
            string status,
            string? description,
            string[] members
        )
        {
            if (operation.Responses?.TryGetValue(status, out var value) is not true || value is not global::Microsoft.OpenApi.OpenApiResponse { Content: { } content }) return;
            foreach (var media in content.Values)
            {
                if (Resolve(media.Schema, context.Document) is not { } schema) continue;
                if (description is { }) schema.Description ??= description;
                for (var i = 0; i + 1 < members.Length; i += 2)
                {
                    DescribeProperty(schema, members[i], members[i + 1]);
                }
            }
        }

        /// <summary>A route, query or header parameter by name.</summary>
        internal static global::Microsoft.OpenApi.OpenApiParameter? Parameter(global::Microsoft.OpenApi.OpenApiOperation operation, string name)
        {
            if (operation.Parameters is null) return null;
            foreach (var item in operation.Parameters)
            {
                if (item is global::Microsoft.OpenApi.OpenApiParameter parameter && string.Equals(parameter.Name, name, global::System.StringComparison.OrdinalIgnoreCase))
                    return parameter;
            }

            return null;
        }

        /// <summary>
        ///     The schema a request or response refers to: the type's schema in the components, which carries its properties; a nullable one
        ///     is a <c>oneOf</c> with null, whose other schema is the type's.
        /// </summary>
        internal static global::Microsoft.OpenApi.OpenApiSchema? Resolve(global::Microsoft.OpenApi.IOpenApiSchema? schema, global::Microsoft.OpenApi.OpenApiDocument? document)
        {
            switch (schema)
            {
                case global::Microsoft.OpenApi.OpenApiSchemaReference reference:
                    return reference.Target as global::Microsoft.OpenApi.OpenApiSchema
                        ?? ( reference.Reference?.Id is { } id && document?.Components?.Schemas?.TryGetValue(id, out var target) is true ? target as global::Microsoft.OpenApi.OpenApiSchema : null );
                case global::Microsoft.OpenApi.OpenApiSchema { Properties: null, OneOf: { Count: > 0 } oneOf }:
                    foreach (var item in oneOf)
                    {
                        if (item is global::Microsoft.OpenApi.OpenApiSchemaReference) return Resolve(item, document);
                    }

                    return null;
                case global::Microsoft.OpenApi.OpenApiSchema inline:
                    return inline;
                default:
                    return null;
            }
        }

        // A property's description; one that refers to a shared schema gets it on the reference, which OpenAPI 3.1 lets override it.
        private static void DescribeProperty(global::Microsoft.OpenApi.OpenApiSchema schema, string name, string description)
        {
            if (schema.Properties?.TryGetValue(name, out var property) is not true) return;
            switch (property)
            {
                case global::Microsoft.OpenApi.OpenApiSchema inline:
                    inline.Description ??= description;
                    break;
                case global::Microsoft.OpenApi.OpenApiSchemaReference reference when string.IsNullOrEmpty(reference.Description):
                    reference.Description = description;
                    break;
            }
        }

        private static void Header(
            global::Microsoft.OpenApi.OpenApiOperation operation,
            string status,
            string name,
            string description,
            string? format,
            global::Microsoft.OpenApi.JsonSchemaType type = global::Microsoft.OpenApi.JsonSchemaType.String
        )
        {
            if (operation.Responses?.TryGetValue(status, out var value) is not true || value is not global::Microsoft.OpenApi.OpenApiResponse response) return;
            // Microsoft.OpenApi leaves the headers null until one is added.
            response.Headers ??= new global::System.Collections.Generic.Dictionary<string, global::Microsoft.OpenApi.IOpenApiHeader>(global::System.StringComparer.OrdinalIgnoreCase);
            response.Headers[name] = new global::Microsoft.OpenApi.OpenApiHeader
            {
                Description = description,
                Schema = new global::Microsoft.OpenApi.OpenApiSchema { Type = type, Format = format },
            };
        }
    }

    /// <summary>
    ///     States a validation rule in the schema of a request member: a property of the request body's schema, or a route, query or
    ///     header parameter. A member the operation doesn't describe, or whose schema is a shared reference (a domain primitive), is left alone.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal readonly struct ApiSchemaRule
    {
        private readonly global::Microsoft.OpenApi.OpenApiSchema? _owner;
        private readonly string? _name;
        private readonly global::Microsoft.OpenApi.OpenApiParameter? _parameter;
        private readonly global::Microsoft.OpenApi.OpenApiSchema? _schema;

        private ApiSchemaRule(global::Microsoft.OpenApi.OpenApiSchema? owner, string? name, global::Microsoft.OpenApi.OpenApiParameter? parameter, global::Microsoft.OpenApi.OpenApiSchema? schema)
        {
            _owner = owner;
            _name = name;
            _parameter = parameter;
            _schema = schema;
        }

        /// <summary>A property of the request body's schema, which is the request type's schema in the document's components.</summary>
        public static ApiSchemaRule Body(global::Microsoft.OpenApi.OpenApiOperation operation, global::Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context, string name)
        {
            if (operation.RequestBody?.Content is not { } content) return default;
            foreach (var media in content.Values)
            {
                if (ApiOpenApi.Resolve(media.Schema, context.Document) is not { Properties: { } properties } owner) continue;
                if (!properties.TryGetValue(name, out var property)) continue;
                return new(owner, name, null, property as global::Microsoft.OpenApi.OpenApiSchema);
            }

            return default;
        }

        /// <summary>A route, query or header parameter.</summary>
        public static ApiSchemaRule Parameter(global::Microsoft.OpenApi.OpenApiOperation operation, string name) =>
            ApiOpenApi.Parameter(operation, name) is { } parameter ? new(null, null, parameter, parameter.Schema as global::Microsoft.OpenApi.OpenApiSchema) : default;

        public ApiSchemaRule Required()
        {
            if (_parameter is { }) _parameter.Required = true;
            if (_owner is { } && _name is { })
            {
                _owner.Required ??= new global::System.Collections.Generic.HashSet<string>(global::System.StringComparer.Ordinal);
                _owner.Required.Add(_name);
            }

            // A member that may be null in C# has a schema that lets it be null, or one with null beside a reference.
            if (_schema is null) return this;
            if (_schema.Type is { } type && type != global::Microsoft.OpenApi.JsonSchemaType.Null) _schema.Type = type & ~global::Microsoft.OpenApi.JsonSchemaType.Null;
            if (_schema.OneOf is not { Count: > 1 } alternatives) return this;
            for (var i = alternatives.Count - 1; i >= 0; i--)
            {
                if (alternatives[i].Type is global::Microsoft.OpenApi.JsonSchemaType.Null) alternatives.RemoveAt(i);
            }

            return this;
        }

        public ApiSchemaRule NotEmpty()
        {
            if (_schema is null) return this;
            if (IsArray) _schema.MinItems ??= 1;
            else if (_schema.Type is { } type && type.HasFlag(global::Microsoft.OpenApi.JsonSchemaType.String)) _schema.MinLength ??= 1;
            return this;
        }

        public ApiSchemaRule MinLength(int value)
        {
            if (_schema is null || value <= 0) return this;
            if (IsArray) _schema.MinItems = value;
            else _schema.MinLength = value;
            return this;
        }

        public ApiSchemaRule MaxLength(int value)
        {
            if (_schema is null || value is < 0 or int.MaxValue) return this;
            if (IsArray) _schema.MaxItems = value;
            else _schema.MaxLength = value;
            return this;
        }

        public ApiSchemaRule Minimum(string value)
        {
            if (_schema is { }) _schema.Minimum = value;
            return this;
        }

        public ApiSchemaRule Maximum(string value)
        {
            if (_schema is { }) _schema.Maximum = value;
            return this;
        }

        // OpenAPI 3.1 (JSON Schema): exclusiveMinimum and exclusiveMaximum are numbers; Microsoft.OpenApi writes them as flags for 3.0.
        public ApiSchemaRule ExclusiveMinimum(string value)
        {
            if (_schema is { }) _schema.ExclusiveMinimum = value;
            return this;
        }

        public ApiSchemaRule ExclusiveMaximum(string value)
        {
            if (_schema is { }) _schema.ExclusiveMaximum = value;
            return this;
        }

        public ApiSchemaRule Pattern(string value)
        {
            if (_schema is { }) _schema.Pattern = value;
            return this;
        }

        public ApiSchemaRule Format(string value)
        {
            if (_schema is { }) _schema.Format = value;
            return this;
        }

        public ApiSchemaRule Enum(params string[] values)
        {
            if (_schema is null) return this;
            var items = new global::System.Collections.Generic.List<global::System.Text.Json.Nodes.JsonNode>();
            foreach (var value in values)
            {
                items.Add(global::System.Text.Json.Nodes.JsonValue.Create(value)!);
            }

            _schema.Enum = items;
            return this;
        }

        private bool IsArray => _schema?.Type is { } type && type.HasFlag(global::Microsoft.OpenApi.JsonSchemaType.Array);
    }
__CONTROLLERS__
}
""";
}
