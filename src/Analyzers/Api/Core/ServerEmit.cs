using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>Emit helpers every server transport shares: handler parameters, building the request, and the Location of a created resource.</summary>
internal static class ServerEmit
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

    public static string KindName(RequestKind kind) => kind switch
    {
        RequestKind.Unary => "unary",
        RequestKind.Void => "void",
        RequestKind.Stream => "stream",
        RequestKind.Infer => "unknown",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>
    ///     The operation's authorization settings as ASP.NET Core's attributes, for a transport whose framework puts the attributes of the method
    ///     that answers on its endpoint, where the authorization middleware reads them before the method runs: an MVC action, and a gRPC service's
    ///     method (Grpc.AspNetCore and protobuf-net.Grpc). One attribute for each policy, as all of them have to pass.
    /// </summary>
    public static IEnumerable<CodeAttribute> AuthorizationAttributes(OperationModel operation)
    {
        const string authorize = "global::Microsoft.AspNetCore.Authorization.Authorize";
        foreach (var policy in operation.Policies) yield return Attribute(authorize, Arg("Policy", Literal(policy)));
        if (!operation.Roles.IsEmpty || !operation.AuthenticationSchemes.IsEmpty)
        {
            var settings = new List<CodeAttributeArgument>();
            if (!operation.Roles.IsEmpty) settings.Add(Arg("Roles", Literal(string.Join(",", operation.Roles))));
            if (!operation.AuthenticationSchemes.IsEmpty) settings.Add(Arg("AuthenticationSchemes", Literal(string.Join(",", operation.AuthenticationSchemes))));
            yield return Attribute(authorize, [.. settings]);
        }

        if (operation.AllowAnonymous) yield return Attribute("global::Microsoft.AspNetCore.Authorization.AllowAnonymous");
    }

    public static string Parameter(MemberModel member) => "@" + Naming.CamelCase(member.Name);

    /// <summary>
    ///     The handler's or action's parameters as syntax: route, query (no body), header and service members, the body, then the sender
    ///     (when <paramref name="service" /> is given) and the cancellation token.
    /// </summary>
    public static IEnumerable<(CodeParameter Parameter, bool HasTryParse, bool IsOptional)> Parameters(OperationModel operation, string? service, string cancellationToken)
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

        if (operation.HasBody) yield return (ApiSyntax.Parameter(Type(operation.WireType), "__body", Attribute("global::Microsoft.AspNetCore.Mvc.FromBody")), false, false);
        if (service is { }) yield return (ApiSyntax.Parameter(Type(service), ServerDispatch.SenderParameter, Attribute("global::Microsoft.AspNetCore.Mvc.FromServices")), false, false);
        yield return (ApiSyntax.Parameter(Type(CancellationTokenType), cancellationToken), false, false);
    }

    /// <summary>
    ///     The statements that build <c>__request</c> from the bound parameters: constructor arguments and initializers for GET/DELETE, the body
    ///     with route, header and service values applied on top for POST/PUT/PATCH.
    /// </summary>
    public static IEnumerable<CodeStatement> BuildRequest(OperationModel operation, string? generatedNamespace = null)
    {
        // An [IfMatch] member arrives as the header's text: the request gets the entity tag without its quotes, converted to its type.
        CodeExpression Bound(MemberModel member) =>
            member.IsEntityTag && generatedNamespace is { } ? EntityTagValue(member, generatedNamespace) : Id(Parameter(member));

        var bound = operation.Members.Where(m => m.Source is BindingSource.Route or BindingSource.Header or BindingSource.Service || !operation.HasBody && m.Source == BindingSource.Query).ToArray();
        if (operation.HasBody)
        {
            yield return Var("__wire", Id("__body"));
            if (bound.Length > 0 && operation.RequestSupportsWith)
            {
                yield return Statement(Assign(Id("__wire"), With(Id("__wire"), bound.Select(m => (m.Name, Bound(m))))));
            }
            else
            {
                foreach (var member in bound) yield return Statement(Assign(Member(Id("__wire"), member.Name), Bound(member)));
            }
        }
        else
        {
            var arguments = operation.Members.Where(m => m.ConstructorIndex >= 0)
                                     .OrderBy(m => m.ConstructorIndex)
                                     .Select(m => bound.Contains(m) ? Bound(m) : NullForgiving(Default));
            var initializers = bound.Where(m => m.ConstructorIndex < 0).Select(m => (m.Name, Bound(m)));
            yield return Var("__wire", New(Type(operation.WireType), arguments, initializers));
        }

        yield return Var("__request", operation.InputType is { } ? Invoke(Member(Id("__wire"), "Create")) : Id("__wire"));
    }

    /// <summary>
    ///     An <c>[IfMatch]</c> member's value from the header's text: none for no header or <c>*</c>, else the entity tag converted to the
    ///     member's type. The server has checked that it converts (<see cref="EntityTagConverts" />) before the request is built.
    /// </summary>
    private static CodeExpression EntityTagValue(MemberModel member, string generatedNamespace)
    {
        var format = generatedNamespace + ".ApiFormat";
        var header = Id(Parameter(member));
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
    public static bool RequiresEntityTag(OperationModel operation) => operation.Members.Any(m => m.IsRequiredEntityTag);

    /// <summary>
    ///     Whether a required <c>[IfMatch]</c> member's header carries no entity tag: no header, an empty one, or <c>*</c>, which names no
    ///     version. Null for a member that may go without one. A server answers 428 when it is true, before the handler runs.
    /// </summary>
    public static CodeExpression? EntityTagMissing(MemberModel member, string generatedNamespace) =>
        member.IsRequiredEntityTag ? IsNull(Invoke(Member(generatedNamespace + ".ApiFormat", "EntityTag"), Id(Parameter(member)))) : null;

    /// <summary>The detail of the problem a server answers when a required <c>[IfMatch]</c> member's header carries no entity tag.</summary>
    public static string EntityTagMissingDetail(MemberModel member) =>
        $"The {member.WireName} header must carry the entity tag of the version this request changes: read the resource and send its ETag as {member.WireName}.";

    /// <summary>
    ///     Whether an <c>[IfMatch]</c> member's header converts to its type, for a type that isn't a string; null for a string, which always
    ///     does. A server answers 400 when it doesn't, before the handler runs.
    /// </summary>
    public static CodeExpression? EntityTagConverts(MemberModel member, string generatedNamespace)
    {
        var format = generatedNamespace + ".ApiFormat";
        var header = Id(Parameter(member));
        return member.EntityTag switch
        {
            EntityTagKind.Bytes => Invoke(Member(format, "IsBase64EntityTag"), header),
            EntityTagKind.Value or EntityTagKind.Object => Invoke(GenericMember(Name(format), "IsEntityTagOf", Type(member.EntityTagType!)), header),
            EntityTagKind.String or EntityTagKind.None => null,
            _ => null,
        };
    }

    /// <summary>The Location of a created resource: the target operation's full route, filled from the response's members.</summary>
    public static CodeExpression LocationSyntax(string route, OperationModel operation, string generatedNamespace, CodeExpression response)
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

    /// <summary>
    ///     What a server does with a union response in <c>__response</c> (or a stream item in <paramref name="response" />): its value case (<c>__value</c>, null for a void value case), then each
    ///     error case (<c>__error0</c>, …), then a null value (a nullable value case, or a default union) through <paramref name="onNull" />. A
    ///     union holding none of its cases is a bug in the handler, so it throws.
    /// </summary>
    public static IEnumerable<CodeStatement> UnionResult(
        OperationModel operation,
        Func<CodeExpression?, IEnumerable<CodeStatement>> onValue,
        Func<UnionCaseModel, CodeExpression, IEnumerable<CodeStatement>> onError,
        Func<IEnumerable<CodeStatement>>? onNull,
        string response = "__response"
    )
    {
        var union = operation.Union!;
        // A nullable union reads its case with ?. (on a Nullable<U>, that reaches U's own Value), so null falls through to onNull.
        var target = union.ValueInterface is { } contract ? Parenthesized(Cast(Type(union.Nullable ? contract + "?" : contract), Id(response))) : Id(response);
        var value = union.Nullable ? ConditionalMember(target, "Value") : Member(target, "Value");
        yield return Var("__case", value);
        yield return If(
            IsType(Id("__case"), Type(operation.ResponseTypeNotNull!), "__value"),
            Block(onValue(operation.Kind == RequestKind.Void ? null : Id("__value")))
        );
        // Pattern variables of an if's condition live in the enclosing block, so each case gets its own.
        for (var index = 0; index < union.Errors.Length; index++)
        {
            var error = union.Errors[index];
            var name = $"__error{index}";
            yield return If(IsType(Id("__case"), Type(error.Type), name), Block(onError(error, Id(name))));
        }

        if (onNull is { }) yield return If(IsNull(Id("__case")), Block(onNull()));
        yield return Throw(
            New(
                Type("global::System.InvalidOperationException"),
                Literal($"{operation.RequestDisplayName} returned a {union.Type.Replace("global::", "")} that holds none of its cases.")
            )
        );
    }

    /// <summary>
    ///     An error case's members, as the arguments of the generated problem helpers: <c>"id", __error.Id, …</c> after the status, case name
    ///     and transport code; a case with problem data passes it first, under the reserved <c>$</c> keys.
    /// </summary>
    public static IEnumerable<CodeExpression> ErrorMembers(UnionCaseModel error, CodeExpression value) =>
        error.ProblemMembers.Concat(error.Members).SelectMany(m => new[] { Literal(m.WireName), Member(value, m.Name) });

    /// <summary>The version an operation is served under: its own, or its host's.</summary>
    public static string? Version(HostModel host, OperationModel operation) => operation.Version ?? host.Version;

    /// <summary>Every version a host's operations are served under, in order of appearance.</summary>
    public static IReadOnlyList<string> Versions(HostModel host) => host.Operations.Select(o => Version(host, o)).OfType<string>().Distinct().ToArray();

    /// <summary>LPAD1024 for a host whose operations have versions that nothing maps.</summary>
    public static void ReportUnmappedVersions(Microsoft.CodeAnalysis.SourceProductionContext output, HostModel host)
    {
        // A version in the path needs nothing; one in the query string needs Asp.Versioning.
        if (host.HasApiVersioning || !host.VersionInQueryString) return;
        foreach (var operation in host.Operations.Where(o => Version(host, o) is { }))
        {
            output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.VersionNotMapped, operation.Location, operation.Name, Version(host, operation)!).ToDiagnostic());
        }
    }

    /// <summary>LPAD1054 for each operation of a host whose request is <c>[Deprecated]</c>, when the server can't send its headers.</summary>
    public static void ReportDeprecatedWithoutVersioning(Microsoft.CodeAnalysis.SourceProductionContext output, HostModel host)
    {
        if (host.WritesVersionHeaders) return;
        foreach (var operation in host.Operations.Where(o => o.DeprecatedOn is { }))
        {
            output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.DeprecatedWithoutVersioning, operation.Location, host.Name, operation.Name).ToDiagnostic());
        }
    }

    /// <summary>
    ///     The entity tag helpers every HTTP transport's <c>ApiFormat</c> has: reading an <c>If-Match</c> header and writing an <c>ETag</c> one.
    /// </summary>
    public const string EntityTagHelpers = """
        /// <summary>
        ///     The opaque value of an <c>If-Match</c> header: its first entity tag, without its quotes and weak prefix. None for no header, an
        ///     empty one and <c>*</c>, which matches any current value; a value that isn't quoted is returned as it is.
        /// </summary>
        public static string? EntityTag(string? header)
        {
            if (header is null) return null;
            var value = header.Trim();
            if (value.Length == 0 || value == "*") return null;
            if (value.StartsWith("W/", global::System.StringComparison.Ordinal)) value = value.Substring(2);
            if (value.Length == 0 || value[0] != '"') return value;
            var end = value.IndexOf('"', 1);
            return end < 0 ? value.Substring(1) : value.Substring(1, end - 1);
        }

        /// <summary>The entity tag of an <c>If-Match</c> header read as base 64; none for no header, <c>*</c> or a value that isn't base 64.</summary>
        public static byte[]? EntityTagBytes(string? header)
        {
            var tag = EntityTag(header);
            if (tag is null) return null;
            var bytes = new byte[(tag.Length + 3) / 4 * 3];
            return global::System.Convert.TryFromBase64String(tag, bytes, out var written) ? global::System.MemoryExtensions.AsSpan(bytes, 0, written).ToArray() : null;
        }

        /// <summary>The entity tag of an <c>If-Match</c> header parsed with the invariant culture; none for no header, <c>*</c> or a value that doesn't parse.</summary>
        public static T? EntityTagValue<T>(string? header) where T : struct, global::System.ISpanParsable<T> =>
            EntityTag(header) is { } tag && T.TryParse(tag, global::System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : null;

        /// <summary>The entity tag of an <c>If-Match</c> header parsed with the invariant culture; none for no header, <c>*</c> or a value that doesn't parse.</summary>
        public static T? EntityTagObject<T>(string? header) where T : class, global::System.ISpanParsable<T> =>
            EntityTag(header) is { } tag && T.TryParse(tag, global::System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : null;

        /// <summary>Whether an <c>If-Match</c> header has no entity tag, or one that parses as <typeparamref name="T" /> with the invariant culture.</summary>
        public static bool IsEntityTagOf<T>(string? header) where T : global::System.ISpanParsable<T> =>
            EntityTag(header) is not { } tag || T.TryParse(tag, global::System.Globalization.CultureInfo.InvariantCulture, out _);

        /// <summary>Whether an <c>If-Match</c> header has no entity tag, or one that is base 64.</summary>
        public static bool IsBase64EntityTag(string? header) => EntityTag(header) is null || EntityTagBytes(header) is { };

        /// <summary>Sends an opaque value as the <c>ETag</c> header, quoted unless it already is an entity tag; none for null or empty.</summary>
        public static void SetETag(global::Microsoft.AspNetCore.Http.HttpResponse response, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            var quoted = value[0] == '"' || value.StartsWith("W/", global::System.StringComparison.Ordinal) && value.Length > 2 && value[2] == '"';
            response.Headers["ETag"] = quoted ? value : string.Concat("\"", value, "\"");
        }

        /// <summary>Sends the entity tag of a value the application keeps as bytes (a row version) as the <c>ETag</c> header, in base 64; none for null or empty.</summary>
        public static void SetETag(global::Microsoft.AspNetCore.Http.HttpResponse response, byte[]? value)
        {
            if (value is { Length: > 0 }) SetETag(response, global::System.Convert.ToBase64String(value));
        }

        /// <summary>Sends the entity tag of a value the application keeps (a counter, a timestamp) as the <c>ETag</c> header, formatted with the invariant culture.</summary>
        public static void SetETag<T>(global::Microsoft.AspNetCore.Http.HttpResponse response, T value) where T : global::System.ISpanFormattable
        {
            if (value is not null) SetETag(response, EntityTagText(value));
        }

        /// <summary>Sends the entity tag of a value the application keeps (a counter, a timestamp) as the <c>ETag</c> header, formatted with the invariant culture; none for null.</summary>
        public static void SetETag<T>(global::Microsoft.AspNetCore.Http.HttpResponse response, T? value) where T : struct, global::System.ISpanFormattable
        {
            if (value is { } found) SetETag(response, EntityTagText(found));
        }

        // A date or time in its round-trip format, which has no spaces (an entity tag can't hold one) and parses back with the invariant culture.
        private static string EntityTagText<T>(T value) where T : global::System.ISpanFormattable =>
            value.ToString(
                value is global::System.DateTimeOffset or global::System.DateTime or global::System.DateOnly or global::System.TimeOnly ? "O" : null,
                global::System.Globalization.CultureInfo.InvariantCulture
            );
""";

    /// <summary>
    ///     The <c>Retry-After</c> helpers every HTTP transport's <c>ApiFormat</c> has: a <c>[RetryAfter]</c> member, a whole number of seconds or a
    ///     <c>TimeSpan</c>, sent in seconds.
    /// </summary>
    public const string RetryAfterHelpers = """
        /// <summary>Sends a number of seconds as the <c>Retry-After</c> header; none for null, and 0 for a negative one.</summary>
        public static void SetRetryAfter(global::Microsoft.AspNetCore.Http.HttpResponse response, long? seconds)
        {
            if (seconds is not { } value) return;
            response.Headers["Retry-After"] = (value < 0 ? 0 : value).ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Sends a <c>TimeSpan</c> as the <c>Retry-After</c> header, in whole seconds rounded up; none for null.</summary>
        public static void SetRetryAfter(global::Microsoft.AspNetCore.Http.HttpResponse response, global::System.TimeSpan? delay) =>
            SetRetryAfter(response, delay is { } value ? (long)global::System.Math.Ceiling(value.TotalSeconds) : null);
""";

    /// <summary>
    ///     The <c>Link</c> helpers every HTTP transport's <c>ApiFormat</c> has: the RFC 8288 links of a page of Foundation's, each the request's
    ///     own path and query string with the parameter that names the page set, so the links keep its other query parameters and its API version.
    /// </summary>
    public const string PageLinkHelpers = """
        /// <summary>Sends the <c>Link</c> header of a cursor page: <c>rel="next"</c> to the page after it; none on the last page.</summary>
        public static void SetCursorPageLinks(global::Microsoft.AspNetCore.Http.HttpContext context, string parameter, string? next)
        {
            if (next is null) return;
            global::Microsoft.AspNetCore.Http.HeaderDictionaryExtensions.Append(context.Response.Headers, "Link", PageLink(context.Request, parameter, next, "next"));
        }

        /// <summary>
        ///     Sends the <c>Link</c> header of an offset page: <c>first</c> and <c>last</c>, <c>prev</c> unless it is the first page and <c>next</c>
        ///     unless it is the last.
        /// </summary>
        public static void SetOffsetPageLinks(global::Microsoft.AspNetCore.Http.HttpContext context, string parameter, int page, int pageSize, long totalCount)
        {
            var last = pageSize > 0 && totalCount > 0 ? (totalCount + pageSize - 1) / pageSize : 1;
            var links = new global::System.Collections.Generic.List<string> { PageLink(context.Request, parameter, "1", "first") };
            if (page > 1) links.Add(PageLink(context.Request, parameter, global::System.Math.Min(page - 1, last).ToString(global::System.Globalization.CultureInfo.InvariantCulture), "prev"));
            if (page < last) links.Add(PageLink(context.Request, parameter, (page + 1).ToString(global::System.Globalization.CultureInfo.InvariantCulture), "next"));
            links.Add(PageLink(context.Request, parameter, last.ToString(global::System.Globalization.CultureInfo.InvariantCulture), "last"));
            global::Microsoft.AspNetCore.Http.HeaderDictionaryExtensions.Append(context.Response.Headers, "Link", string.Join(", ", links));
        }

        // <path?query>; rel="relation": the request's path and query string, with the parameter set to the value where it was, or added last.
        private static string PageLink(global::Microsoft.AspNetCore.Http.HttpRequest request, string parameter, string value, string relation)
        {
            var link = new global::System.Text.StringBuilder("<").Append(request.PathBase.Add(request.Path).ToUriComponent());
            var separator = '?';
            var set = false;
            foreach (var pair in request.Query)
            {
                var name = global::System.Uri.EscapeDataString(pair.Key);
                if (string.Equals(pair.Key, parameter, global::System.StringComparison.OrdinalIgnoreCase))
                {
                    if (set) continue;
                    link.Append(separator).Append(name).Append('=').Append(global::System.Uri.EscapeDataString(value));
                    separator = '&';
                    set = true;
                    continue;
                }

                foreach (var item in pair.Value)
                {
                    link.Append(separator).Append(name).Append('=').Append(global::System.Uri.EscapeDataString(item ?? ""));
                    separator = '&';
                }
            }

            if (!set) link.Append(separator).Append(global::System.Uri.EscapeDataString(parameter)).Append('=').Append(global::System.Uri.EscapeDataString(value));
            return link.Append(">; rel=\"").Append(relation).Append('"').ToString();
        }
""";

    /// <summary>
    ///     The conditional GET helpers every HTTP transport's <c>ApiFormat</c> has: the <c>Cache-Control</c> of a GET whose response has an
    ///     <c>[ETag]</c> member, and whether its <c>If-None-Match</c> matches the entity tag, so it answers 304.
    /// </summary>
    public const string ConditionalGetHelpers = """
        /// <summary>
        ///     Sends <c>Cache-Control: private, no-cache</c>, so the client keeps the response and asks again with <c>If-None-Match</c>. A
        ///     <c>Cache-Control</c> the application or the handler set stays.
        /// </summary>
        public static void SetRevalidate(global::Microsoft.AspNetCore.Http.HttpResponse response)
        {
            if (string.IsNullOrEmpty(response.Headers.CacheControl.ToString())) response.Headers.CacheControl = "private, no-cache";
        }

        /// <summary>
        ///     Whether the request's <c>If-None-Match</c> matches the <c>ETag</c> the response carries, compared weakly (a <c>W/</c> prefix on
        ///     either side is ignored): <c>*</c>, or any entity tag of its list.
        /// </summary>
        public static bool IsNotModified(global::Microsoft.AspNetCore.Http.HttpRequest request, global::Microsoft.AspNetCore.Http.HttpResponse response)
        {
            // Several If-None-Match headers are one list, joined with commas.
            var header = request.Headers.IfNoneMatch.ToString();
            if (header.Length == 0) return false;
            var current = EntityTag(response.Headers.ETag.ToString());
            var position = 0;
            while (position < header.Length)
            {
                var c = header[position];
                if (c == ',' || char.IsWhiteSpace(c))
                {
                    position++;
                    continue;
                }

                if (c == '*') return true;
                if (string.CompareOrdinal(header, position, "W/", 0, 2) == 0) position += 2;
                string tag;
                if (position < header.Length && header[position] == '"')
                {
                    // A quoted entity tag ends at the next quote; it can hold a comma.
                    var end = header.IndexOf('"', position + 1);
                    if (end < 0) end = header.Length;
                    tag = header.Substring(position + 1, end - position - 1);
                    position = end + 1;
                }
                else
                {
                    var end = header.IndexOf(',', position);
                    if (end < 0) end = header.Length;
                    tag = header.Substring(position, end - position).Trim();
                    position = end;
                }

                if (!string.IsNullOrEmpty(current) && string.Equals(tag, current, global::System.StringComparison.Ordinal)) return true;
            }

            return false;
        }
""";

    /// <summary>The helpers each HTTP transport's <c>ApiFormat</c> gets in place of its <c>/*EntityTagHelpers*/</c> marker.</summary>
    public static string ResponseHeaderHelpers => EntityTagHelpers.TrimEnd() + "\n\n" + RetryAfterHelpers.TrimEnd() + "\n\n" + PageLinkHelpers.TrimEnd() + "\n\n" + ConditionalGetHelpers.TrimEnd();

    /// <summary>
    ///     The statement that sends the <c>Link</c> header of a paged response, or none: <c>ApiFormat.SetCursorPageLinks(context, "after",
    ///     value.Next)</c> or <c>ApiFormat.SetOffsetPageLinks(context, "page", value.Page, value.PageSize, value.TotalCount)</c>.
    /// </summary>
    public static IEnumerable<CodeStatement> SetPageLinks(OperationModel operation, string format, CodeExpression context, CodeExpression value)
    {
        switch (operation.Paging)
        {
            case PageKind.Cursor:
                yield return Statement(Invoke(Member(format, "SetCursorPageLinks"), context, Literal(operation.PageParameter!), Member(value, "Next")));
                break;
            case PageKind.Offset:
                yield return Statement(
                    Invoke(Member(format, "SetOffsetPageLinks"), context, Literal(operation.PageParameter!), Member(value, "Page"), Member(value, "PageSize"), Member(value, "TotalCount"))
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
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> GroupVersions(IEnumerable<HostModel> hosts) =>
        hosts.SelectMany(h => h.Operations.Where(o => h.VersionSegment(o) is { }).Select(o => (h.Group, Version: Version(h, o)!)))
             .GroupBy(x => x.Group, StringComparer.Ordinal)
             .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(x => x.Version).Distinct(StringComparer.Ordinal)], StringComparer.Ordinal);

    /// <summary>
    ///     <c>private static readonly ApiVersion[] __apiVersions</c>: the versions of the host's API group, for a host with an operation that
    ///     reports its version; none otherwise.
    /// </summary>
    public static IEnumerable<CodeMember> VersionsMember(HostModel host, IReadOnlyDictionary<string, IReadOnlyList<string>> groupVersions)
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
        HostModel host,
        OperationModel operation,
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
    public static bool WritesVersionHeaders(IEnumerable<HostModel> hosts) => hosts.Any(h => h.Operations.Any(o => h.ReportsVersion(o) || h.WritesDeprecation(o)));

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
