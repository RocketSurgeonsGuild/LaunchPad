
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Http;

/// <summary>Emit helpers the HTTP servers share: handler parameters, building the request, and the headers of an answer.</summary>
internal static class HttpEmit
{
    public static string Verb(HttpVerb verb) => verb switch
    {
        HttpVerb.Get => "GET",
        HttpVerb.Post => "POST",
        HttpVerb.Put => "PUT",
        HttpVerb.Patch => "PATCH",
        HttpVerb.Delete => "DELETE",
        _ => throw new ArgumentOutOfRangeException(nameof(verb)),
    };

    public static string Parameter(MemberModel member) => Parameter(member.Name);

    private static string Parameter(string member) => "@" + Identifiers.CamelCase(member);

    // The parameter that has the service of a member. One that isn't a member the operation binds, but is the request's behind an input or is written
    // by another generator, has a name of its own.
    private static string ServiceParameter(HttpOperation operation, bool isInput, FilledMember member) =>
        IsBound(operation, isInput, member) ? Parameter(member.Name) : ( isInput ? "__inputService" : "__service" ) + member.Name;

    private static bool IsBound(HttpOperation operation, bool isInput, FilledMember member) =>
        ( isInput || operation.InputType is null ) && operation.Members.Any(m => m.Source == BindingSource.Service && m.Name == member.Name);

    /// <summary>The services the server fills in that are no member the operation binds, each with the name of its parameter.</summary>
    public static IEnumerable<(string Parameter, FilledMember Member)> OtherServices(HttpOperation operation) =>
        ( operation.InputFilling?.Members ?? EquatableArray<FilledMember>.Empty ).Select(static m => (IsInput: true, Member: m))
           .Concat(( operation.Filling?.Members ?? EquatableArray<FilledMember>.Empty ).Select(static m => (IsInput: false, Member: m)))
           .Where(m => m.Member.Service is { } && !IsBound(operation, m.IsInput, m.Member))
           .Select(m => (ServiceParameter(operation, m.IsInput, m.Member), m.Member));

    /// <summary>
    ///     The handler's or action's parameters as syntax: route, query (no body), header and service members, the body, then the sender
    ///     (when <paramref name="withSender" /> is set) and the cancellation token.
    /// </summary>
    public static IEnumerable<(CodeParameter Parameter, bool HasTryParse, bool IsOptional)> Parameters(
        HttpOperation operation,
        bool withSender,
        string cancellationToken,
        string bodyAttribute = "global::Microsoft.AspNetCore.Mvc.FromBody"
    )
    {
        foreach (var member in operation.Members)
        {
            var binding = member.Source switch
            {
                BindingSource.Route => "FromRoute",
                BindingSource.Query when !operation.HasBody => "FromQuery",
                BindingSource.Header => "FromHeader",
                BindingSource.Service => "FromServices",
                BindingSource.Query or BindingSource.Body or BindingSource.Ignored => null,
                _ => null,
            };
            if (binding is null) continue;
            var attribute = member.Source == BindingSource.Service
                ? Attribute("global::Microsoft.AspNetCore.Mvc.FromServices")
                : Attribute("global::Microsoft.AspNetCore.Mvc." + binding, Arg("Name", Literal(member.WireName)));
            yield return (ApiSyntax.Parameter(Type(member.Type), Parameter(member), attribute), member.Source != BindingSource.Service && member.ParseKind != ParseKind.String, member.Source != BindingSource.Service && member.IsNullable);
        }

        foreach (var (parameter, member) in OtherServices(operation))
        {
            yield return (ApiSyntax.Parameter(Type(member.IsNullable ? member.Service + "?" : member.Service!), parameter, Attribute("global::Microsoft.AspNetCore.Mvc.FromServices")), false, false);
        }

        if (operation.HasBody) yield return (ApiSyntax.Parameter(Type(operation.WireType), "__body", Attribute(bodyAttribute)), false, false);
        if (withSender) yield return (ApiSyntax.Parameter(Type(ServerDispatch.SenderType), ServerDispatch.SenderParameter, Attribute("global::Microsoft.AspNetCore.Mvc.FromServices")), false, false);
        yield return (ApiSyntax.Parameter(Type(CancellationTokenType), cancellationToken), false, false);
    }

    /// <summary>
    ///     The statements that build <c>__request</c> from the bound parameters: constructor arguments and initializers for GET/DELETE, the body
    ///     with route and header values applied on top for POST/PUT/PATCH. What the server fills comes last (<see cref="RequestEmit" />).
    /// </summary>
    public static IEnumerable<CodeStatement> BuildRequest(HttpOperation operation, string? generatedNamespace = null)
    {
        // An [IfMatch] member arrives as the header's text: the request gets the entity tag without its quotes, converted to its type.
        CodeExpression Bound(MemberModel member) =>
            member.IsEntityTag && generatedNamespace is { } ? EntityTagValue(member, generatedNamespace)
            // The key arrives as the header's text, and no header is no key.
            : member.KeyType is { } key ? new CodeLiteral($"({Parameter(member)} is null ? default({key}?) : new {key}({Parameter(member)}))")
            : Id(Parameter(member));

        var bound = operation.Members.Where(m => m.Source is BindingSource.Route or BindingSource.Header || !operation.HasBody && m.Source is BindingSource.Query or BindingSource.Service).ToArray();
        if (operation.HasBody)
        {
            yield return Var(RequestEmit.Wire, Id("__body"));
            if (bound.Length > 0 && operation.RequestSupportsWith)
            {
                yield return Statement(Assign(Id(RequestEmit.Wire), With(Id(RequestEmit.Wire), bound.Select(m => (m.Name, Bound(m))))));
            }
            else
            {
                foreach (var member in bound) yield return Statement(Assign(Member(Id(RequestEmit.Wire), member.Name), Bound(member)));
            }
        }
        else
        {
            var arguments = operation.Members.Where(m => m.ConstructorIndex >= 0)
                                     .OrderBy(m => m.ConstructorIndex)
                                     .Select(m => bound.Contains(m) ? Bound(m) : new CodeLiteral(m.ParameterDefault!));
            var initializers = operation.Members.Where(m => m.ConstructorIndex < 0 && ( m.IsRequired || bound.Contains(m) )).Select(m => (m.Name, bound.Contains(m) ? Bound(m) : NullForgiving(Default)));
            yield return Var(RequestEmit.Wire, New(Type(operation.WireType), arguments, initializers));
        }

        foreach (var statement in RequestEmit.Request(operation, null, (isInput, m) => Id(ServiceParameter(operation, isInput, m)))) yield return statement;
    }

    /// <summary>
    ///     An <c>[IfMatch]</c> member's value from the header's text: none for no header or <c>*</c>, else the entity tag converted to the
    ///     member's type. The server has checked that it converts (<see cref="EntityTagConverts" />) before the request is built.
    /// </summary>
    private static CodeExpression EntityTagValue(MemberModel member, string generatedNamespace)
    {
        var format = generatedNamespace + ".ApiFormat";
        var header = Id(Parameter(member));
        if (member.EntityTagCount != EntityTagCount.One)
        {
            // The server has checked that a required one is there, so only an optional one can be null.
            CodeExpression tags = member.EntityTag switch
            {
                EntityTagKind.Bytes => Invoke(Member(format, "EntityTagsBytes"), header),
                EntityTagKind.Value or EntityTagKind.Object => Invoke(GenericMember(Name(format), "EntityTagsOf", Type(member.EntityTagType!)), header),
                EntityTagKind.String or EntityTagKind.None => Invoke(Member(format, "EntityTags"), header),
                _ => Invoke(Member(format, "EntityTags"), header),
            };
            if (member.EntityTagCount == EntityTagCount.Array) tags = ConditionalInvoke(tags, "ToArray");
            return member.IsNullable ? tags : NullForgiving(tags);
        }

        var value = member.EntityTag switch
        {
            EntityTagKind.Bytes => Invoke(Member(format, "EntityTagBytes"), header),
            EntityTagKind.Value => Invoke(GenericMember(Name(format), "EntityTagValue", Type(member.EntityTagType!)), header),
            EntityTagKind.Object => Invoke(GenericMember(Name(format), "EntityTagObject", Type(member.EntityTagType!)), header),
            EntityTagKind.String or EntityTagKind.None => Invoke(Member(format, "EntityTag"), header),
            _ => Invoke(Member(format, "EntityTag"), header),
        };
        return member.IsNullable
            ? value
            : member.EntityTag == EntityTagKind.Value ? Invoke(Member(value, "GetValueOrDefault")) : NullForgiving(value);
    }

    /// <summary>428 Precondition Required: the status a server answers for a request without the entity tag its operation requires.</summary>
    public const int PreconditionRequired = 428;

    /// <summary>The title of the problem a server answers with <see cref="PreconditionRequired" />.</summary>
    public const string PreconditionRequiredTitle = "Precondition required";

    /// <summary>Whether an operation has an <c>[IfMatch]</c> member that isn't nullable, so a request without an entity tag answers 428.</summary>
    public static bool RequiresEntityTag(HttpOperation operation) => operation.Members.Any(m => m.IsRequiredEntityTag);

    /// <summary>
    ///     Whether a required <c>[IfMatch]</c> member's header carries no entity tag: no header, an empty one, or <c>*</c>, which names no
    ///     version. Null for a member that may go without one. A server answers 428 when it is true, before the handler runs.
    /// </summary>
    public static CodeExpression? EntityTagMissing(MemberModel member, string generatedNamespace) =>
        member.IsRequiredEntityTag ? IsNull(Invoke(Member(generatedNamespace + ".ApiFormat", "EntityTags"), Id(Parameter(member)))) : null;

    /// <summary>The detail of the problem a server answers when a required <c>[IfMatch]</c> member's header carries no entity tag.</summary>
    public static string EntityTagMissingDetail(MemberModel member) =>
        $"The {member.WireName} header must carry the entity tag of the version this request changes: read the resource and send its ETag as {member.WireName}.";

    /// <summary>
    ///     Whether an <c>[IfMatch]</c> member's header converts to its type: it lists one entity tag, or any number for a member that is a list, and
    ///     each is a value of the type. Null for a member that isn't an entity tag. A server answers 400 when it doesn't, before the handler runs.
    /// </summary>
    public static CodeExpression? EntityTagConverts(MemberModel member, string generatedNamespace)
    {
        var format = generatedNamespace + ".ApiFormat";
        CodeExpression[] arguments = member.EntityTagCount == EntityTagCount.One ? [Id(Parameter(member))] : [Id(Parameter(member)), True];
        return member.EntityTag switch
        {
            EntityTagKind.Bytes => Invoke(Member(format, "IsBase64EntityTag"), arguments),
            EntityTagKind.Value or EntityTagKind.Object => Invoke(GenericMember(Name(format), "IsEntityTagOf", Type(member.EntityTagType!)), arguments),
            EntityTagKind.String => Invoke(Member(format, "IsEntityTag"), arguments),
            EntityTagKind.None => null,
            _ => null,
        };
    }

    /// <summary>The Location of a created resource: the target operation's full route, filled from the response's members.</summary>
    public static CodeExpression LocationSyntax(string route, HttpOperation operation, string generatedNamespace, CodeExpression response)
    {
        var path = "/" + route.Trim('/');
        var tokens = RouteText.Tokens(route).ToArray();
        var parts = new List<CodeExpression>();
        var position = 0;
        for (var index = 0; index < tokens.Length; index++)
        {
            var start = path.IndexOf('{', position);
            var end = path.IndexOf('}', start);
            if (start > position) parts.Add(Literal(path[position..start]));
            var value = Invoke(Member(generatedNamespace + ".ApiFormat", "Value"), Member(response, operation.CreatedLocationTokens[index]));
            parts.Add(Invoke(Member("global::System.Uri", "EscapeDataString"), value));
            position = end + 1;
        }

        if (position < path.Length) parts.Add(Literal(path[position..]));
        return Concat(parts);
    }

    /// <summary>The version an operation is served under: its own, or its host's.</summary>
    public static string? Version(HttpHost host, HttpOperation operation) => operation.Version ?? host.Version;

    /// <summary>Every version a host's operations are served under, in order of appearance.</summary>
    public static IReadOnlyList<string> Versions(HttpHost host) => host.Operations.Select(o => Version(host, o)).OfType<string>().Distinct().ToArray();

    /// <summary><c>ApiFormat.KeepPrivate(context.Response);</c> for a GET whose request has an access rule, before anything is answered; else nothing.</summary>
    public static IEnumerable<CodeStatement> KeepPrivate(HttpOperation operation, string generatedNamespace, CodeExpression context)
    {
        if (operation.IsPrivateGet) yield return Statement(Invoke(Member($"{generatedNamespace}.ApiFormat", "KeepPrivate"), Member(context, "Response")));
    }

    /// <summary>The helpers each HTTP transport's <c>ApiFormat</c> gets in place of its <c>/*EntityTagHelpers*/</c> marker.</summary>
    public static string ResponseHeaderHelpers { get; } = string.Join("\n\n", new[] { "EntityTags", "RetryAfter", "PageLinks", "ConditionalGet", "PrivateGet" }.Select(HelperSources.Members));

    /// <summary>
    ///     The statement that sends the <c>Link</c> header of a paged response, or none: <c>ApiFormat.SetCursorPageLinks(context, "after",
    ///     value.Next)</c> or <c>ApiFormat.SetOffsetPageLinks(context, "page", value.Page, OffsetPages.Count(value.TotalCount, value.PageSize))</c>.
    /// </summary>
    public static IEnumerable<CodeStatement> SetPageLinks(HttpOperation operation, string format, CodeExpression context, CodeExpression value)
    {
        switch (operation.Paging)
        {
            case PageKind.Cursor:
                yield return Statement(Invoke(Member(format, "SetCursorPageLinks"), context, Literal(operation.PageParameter!), Member(value, "Next")));
                break;
            case PageKind.Offset:
                yield return Statement(
                    Invoke(
                        Member(format, "SetOffsetPageLinks"),
                        context,
                        Literal(operation.PageParameter!),
                        Member(value, "Page"),
                        Invoke(Member("global::Rocket.Surgery.LaunchPad.Foundation.OffsetPages", "Count"), Member(value, "TotalCount"), Member(value, "PageSize"))
                    )
                );
                break;
            case PageKind.None:
            default:
                break;
        }
    }

    /// <summary>The static field of a host that holds every version of its API group, which its endpoints report.</summary>
    public const string VersionsField = "__apiVersions";

    /// <summary>
    ///     Every version the generator knows for each API group: the versions of the operations whose version is in the path, on every host of
    ///     the group. A version in the query string is Asp.Versioning's to report.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> GroupVersions(IEnumerable<HttpHost> hosts) =>
        hosts.SelectMany(h => h.Operations.Where(o => h.VersionSegment(o) is { }).Select(o => (h.Group, Version: Version(h, o)!)))
             .GroupBy(x => x.Group, StringComparer.Ordinal)
             .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(x => x.Version).Distinct(StringComparer.Ordinal)], StringComparer.Ordinal);

    /// <summary>
    ///     <c>private static readonly ApiVersion[] __apiVersions</c>: the versions of the host's API group, for a host with an operation that
    ///     reports its version; none otherwise.
    /// </summary>
    public static IEnumerable<CodeMember> VersionsMember(HttpHost host, IReadOnlyDictionary<string, IReadOnlyList<string>> groupVersions)
    {
        if (!host.Operations.Any(host.ReportsVersion) || !groupVersions.TryGetValue(host.Group, out var versions)) yield break;
        yield return Field(
            Modifiers(Microsoft.CodeAnalysis.CSharp.SyntaxKind.PrivateKeyword, Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword, Microsoft.CodeAnalysis.CSharp.SyntaxKind.ReadOnlyKeyword),
            Type("global::Asp.Versioning.ApiVersion[]"),
            VersionsField,
            NewArray(Type("global::Asp.Versioning.ApiVersion"), versions.Select(ApiVersion))
        );
    }

    /// <summary>
    ///     The statements that write an operation's version headers before its handler runs: the dates of its <c>[Deprecated]</c> request first,
    ///     so they win over its version's policies, then, for a version in the path, its group's versions and its version's policies.
    /// </summary>
    public static IEnumerable<CodeStatement> VersionHeaders(
        HttpHost host,
        HttpOperation operation,
        IReadOnlyDictionary<string, IReadOnlyList<string>> groupVersions,
        string generatedNamespace,
        CodeExpression context
    )
    {
        var headers = generatedNamespace + ".ApiVersionHeaders";
        if (host.WritesDeprecation(operation))
        {
            yield return Statement(
                Invoke(Member(headers, "Deprecate"), Member(context, "Response"), Literal(operation.DeprecatedOn), Literal(operation.SunsetOn), Literal(operation.DeprecationLink))
            );
        }

        if (!host.ReportsVersion(operation) || !groupVersions.TryGetValue(host.Group, out var versions)) yield break;
        var index = versions.ToList().IndexOf(Version(host, operation)!);
        yield return Statement(Invoke(Member(headers, "Report"), context, Literal(host.Group), Index(Id(VersionsField), Literal(index)), Id(VersionsField)));
    }

    /// <summary>Whether an operation of the hosts writes version headers, so the transport needs its <c>ApiVersionHeaders</c>.</summary>
    public static bool WritesVersionHeaders(IEnumerable<HttpHost> hosts) => hosts.Any(h => h.Operations.Any(o => h.ReportsVersion(o) || h.WritesDeprecation(o)));

    /// <summary>The source of a transport's <c>ApiVersionHeaders</c>, in <paramref name="generatedNamespace" />, for a server that references Asp.Versioning.Http.</summary>
    public static string VersionHeaderHelpers(string generatedNamespace) => VersionHeaderSource.Replace("/*Namespace*/", generatedNamespace.Replace("global::", ""));

    private const string VersionHeaderSource = """
// <auto-generated/>
#nullable enable
#pragma warning disable
namespace /*Namespace*/
{
    /// <summary>
    ///     The version headers a generated endpoint writes before its handler runs (ADR-0017). A route whose version is in the path is mapped by
    ///     routing alone, so Asp.Versioning neither selects it nor reports it: the endpoint sends its API group's <c>api-supported-versions</c>
    ///     and <c>api-deprecated-versions</c>, and the <c>Sunset</c>, <c>Deprecation</c> and <c>Link</c> headers of its version's policies. A
    ///     <c>[Deprecated]</c> request sends its own dates on any route, in place of its version's policies.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiVersionHeaders
    {
        /// <summary>
        ///     Reports the versions of an API group and the policies of one of them, as Asp.Versioning reports an endpoint it maps, when
        ///     <c>ReportApiVersions</c> is on. A policy is found by the group's name and the version, then by the name, then by the version alone. A
        ///     version whose deprecation policy is in effect is listed as deprecated. A header already sent stays.
        /// </summary>
        public static void Report(
            global::Microsoft.AspNetCore.Http.HttpContext context,
            string group,
            global::Asp.Versioning.ApiVersion version,
            global::Asp.Versioning.ApiVersion[] versions
        )
        {
            var services = context.RequestServices;
            if (services.GetService(typeof(global::Microsoft.Extensions.Options.IOptions<global::Asp.Versioning.ApiVersioningOptions>))
                    is not global::Microsoft.Extensions.Options.IOptions<global::Asp.Versioning.ApiVersioningOptions> { Value.ReportApiVersions: true })
                return;
            var sunsets = services.GetService(typeof(global::Asp.Versioning.IPolicyManager<global::Asp.Versioning.SunsetPolicy>)) as global::Asp.Versioning.IPolicyManager<global::Asp.Versioning.SunsetPolicy>;
            var deprecations = services.GetService(typeof(global::Asp.Versioning.IPolicyManager<global::Asp.Versioning.DeprecationPolicy>)) as global::Asp.Versioning.IPolicyManager<global::Asp.Versioning.DeprecationPolicy>;
            var now = ( services.GetService(typeof(global::System.TimeProvider)) as global::System.TimeProvider ?? global::System.TimeProvider.System ).GetUtcNow();
            var supported = new global::System.Collections.Generic.List<global::Asp.Versioning.ApiVersion>(versions.Length);
            var deprecated = new global::System.Collections.Generic.List<global::Asp.Versioning.ApiVersion>();
            foreach (var each in versions)
            {
                if (deprecations is not null && global::Asp.Versioning.IPolicyManagerExtensions.TryResolvePolicy(deprecations, group, each, out var policy) && policy.IsEffective(now))
                    deprecated.Add(each);
                else
                    supported.Add(each);
            }

            var response = context.Response;
            if (services.GetService(typeof(global::Asp.Versioning.IReportApiVersions)) is global::Asp.Versioning.IReportApiVersions reporter)
                reporter.Report(response, new global::Asp.Versioning.ApiVersionModel(supported, deprecated));
            global::System.DateTimeOffset? ends = null;
            if (sunsets is not null && global::Asp.Versioning.IPolicyManagerExtensions.TryResolvePolicy(sunsets, group, version, out var sunset))
            {
                ends = sunset.Date;
                global::Microsoft.AspNetCore.Http.HttpResponseExtensions.WriteSunsetPolicy(response, sunset);
            }

            // As Asp.Versioning does: a deprecation that only takes effect after the sunset isn't sent.
            if (deprecations is not null
             && global::Asp.Versioning.IPolicyManagerExtensions.TryResolvePolicy(deprecations, group, version, out var deprecation)
             && ( ends is not { } day || deprecation.IsEffective(day) ))
                global::Microsoft.AspNetCore.Http.HttpResponseExtensions.WriteDeprecationPolicy(response, deprecation);
        }

        /// <summary>
        ///     Sends the dates of a <c>[Deprecated]</c> request: <c>Deprecation</c> as <c>@</c> and the Unix time of the day (RFC 9745), <c>Sunset</c>
        ///     as an HTTP date (RFC 8594), and the link as <c>rel="deprecation"</c>, and <c>rel="sunset"</c> too when there is a sunset. Asp.Versioning
        ///     leaves a header that is already there alone, so these win over the version's policies.
        /// </summary>
        public static void Deprecate(global::Microsoft.AspNetCore.Http.HttpResponse response, string date, string? sunset, string? link)
        {
            var headers = response.Headers;
            headers["Deprecation"] = "@" + Day(date).ToUnixTimeSeconds().ToString(global::System.Globalization.CultureInfo.InvariantCulture);
            if (sunset is not null) headers["Sunset"] = Day(sunset).ToString("r", global::System.Globalization.CultureInfo.InvariantCulture);
            if (link is null) return;
            global::Microsoft.AspNetCore.Http.HeaderDictionaryExtensions.Append(headers, "Link", "<" + link + ">; rel=\"deprecation\"");
            if (sunset is not null) global::Microsoft.AspNetCore.Http.HeaderDictionaryExtensions.Append(headers, "Link", "<" + link + ">; rel=\"sunset\"");
        }

        // A day, yyyy-MM-dd, at midnight UTC.
        private static global::System.DateTimeOffset Day(string day) =>
            global::System.DateTimeOffset.ParseExact(
                day,
                "yyyy-MM-dd",
                global::System.Globalization.CultureInfo.InvariantCulture,
                global::System.Globalization.DateTimeStyles.AssumeUniversal | global::System.Globalization.DateTimeStyles.AdjustToUniversal
            );
    }
}
""";

    /// <summary><c>global::Asp.Versioning.ApiVersionParser.Default.Parse("1.0")</c>.</summary>
    public static CodeExpression ApiVersion(string version) => Invoke(Member(Member("global::Asp.Versioning.ApiVersionParser", "Default"), "Parse"), Literal(version));
}
