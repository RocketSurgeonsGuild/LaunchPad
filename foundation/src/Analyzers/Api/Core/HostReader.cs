using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>
///     Reads an operation host and every operation it lists into equatable models. All semantic work happens here, against the current
///     compilation, so the emit step only ever sees records.
/// </summary>
internal static class HostReader
{
    public static HostReading Read(
        INamedTypeSymbol host,
        Compilation compilation,
        bool hasMediator,
        IReadOnlyDictionary<string, DocumentationEntry> documentation,
        CancellationToken cancellationToken
    )
    {
        var diagnostics = new List<DiagnosticInfo>();
        var (kind, _) = HostInference.Infer(host, compilation);
        var settings = host.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.OperationHostAttribute));
        var hostArgs = Named(settings);
        var hostNoun = Naming.HostNoun(host.Name);
        var group = String(hostArgs, "Group") ?? Naming.KebabCase(hostNoun);

        if (!hasMediator && kind != HostKind.Unknown)
        {
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.NoMediator, LocationInfo.From(host), host.Name, "the project does not reference " + KeryxMediator.Name));
        }

        var entries = host.GetAttributes()
                          .Where(a => a.AttributeClass is { IsGenericType: true } c && c.Is(KnownNames.OperationAttribute))
                          .ToArray();

        // A host whose own authorization would be ignored, or that would be served at another address, serves nothing, as an error alone can be
        // turned off. Nor does a nested host (LPAD1010): its server would be a class of its own, without the attributes of the one that was written.
        var declaredRoutes = kind is HostKind.Controller ? DeclaredRoutes(host, hostArgs) : [];
        var authorizes = CanAuthorize(host, kind, entries, diagnostics);
        var isServed = HasAddress(host, kind, settings, declaredRoutes, diagnostics) && authorizes && host.ContainingType is null;
        var operations = new List<OperationModel>();
        var locations = new List<LocationInfo>();
        if (isServed && hasMediator)
        {
            // A proto-first host implements the rpcs of its Grpc.Tools service base: each operation is matched to one.
            var serviceBase = kind == HostKind.GrpcProtoService ? HostInference.ProtoServiceBase(host) : null;
            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var location = LocationInfo.From(entry) ?? LocationInfo.None;
                var operation = ReadOperation(entry, location, host, hostNoun, kind, compilation, documentation, diagnostics);
                if (operation is { } && serviceBase is { }) operation = ProtoRpcs.Match(host, serviceBase, operation, location, diagnostics);
                if (operation is null) continue;
                operations.Add(operation);
                locations.Add(location);
            }

            foreach (var duplicate in DuplicateRoutes(operations, kind, String(hostArgs, "Version")))
            {
                var first = operations[duplicate[0]];
                foreach (var index in duplicate.Skip(1))
                {
                    var other = operations[index];
                    diagnostics.Add(
                        DiagnosticInfo.Create(ApiDiagnostics.DuplicateRoute, locations[index], first.Verb.ToString().ToUpperInvariant(), RouteText.Join(group, first.Route), first.Name, other.Name)
                    );
                }
            }
        }

        var model = new HostModel(
            host.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
            host.Name,
            host.FullyQualified(),
            host.DeclaredAccessibility == Accessibility.Public ? "public" : "internal",
            kind,
            group,
            String(hostArgs, "RoutePrefix") ?? "api",
            String(hostArgs, "Version"),
            Bool(hostArgs, "VersionInQueryString") ?? false,
            host.BaseType is { SpecialType: not SpecialType.System_Object },
            // One that can't be read is still the application's: the controller gets no other route beside it.
            declaredRoutes is [var declaredRoute, ..] ? Template(declaredRoute) ?? "" : null,
            host.GetAttributes().Any(a => a.AttributeClass.Is("Microsoft.AspNetCore.Mvc.ApiControllerAttribute")),
            host.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ExtendObjectTypeAttribute)),
            // Asp.Versioning maps the versions: its Minimal API version sets, or for controllers its MVC application model, which applies the
            // attributes (Asp.Versioning.Http alone brings the attributes in, but MVC then ignores them).
            kind switch
            {
                HostKind.MinimalApi => compilation.GetTypeByMetadataName("Asp.Versioning.Builder.ApiVersionSet") is { },
                HostKind.Controller => compilation.GetTypeByMetadataName("Asp.Versioning.ApiVersioningApplicationModelProvider") is { },
                HostKind.Unknown or HostKind.GrpcService or HostKind.GrpcProtoService or HostKind.GraphQLQuery or HostKind.GraphQLMutation => false,
                _ => false,
            },
            // A gRPC service host's GetProto() needs protobuf-net.Grpc.Reflection's schema generator.
            kind == HostKind.GrpcService && compilation.GetTypeByMetadataName("ProtoBuf.Grpc.Reflection.SchemaGenerator") is { },
            // The OpenAPI transformers need Microsoft.AspNetCore.OpenApi; without it an HTTP host describes itself through metadata alone.
            kind is HostKind.MinimalApi or HostKind.Controller && compilation.GetTypeByMetadataName(OpenApiEmit.TransformerContext) is { },
            hasMediator,
            operations.ToEquatableArray(),
            // The version headers are written with Asp.Versioning.Http's policy managers and reporter, on either HTTP transport.
            kind is HostKind.MinimalApi or HostKind.Controller && compilation.GetTypeByMetadataName("Asp.Versioning.IReportApiVersions") is { },
            compilation.GetTypeByMetadataName(AccessStatements.RequireAccessOf) is { },
            compilation.GetTypeByMetadataName(OpenApiEmit.ThrownFailures) is { }
        );
        return new(model, diagnostics.ToEquatableArray(), LocationInfo.From(host) ?? LocationInfo.None, locations.ToEquatableArray());
    }

    private static OperationModel? ReadOperation(
        AttributeData entry,
        LocationInfo location,
        INamedTypeSymbol host,
        string hostNoun,
        HostKind hostKind,
        Compilation compilation,
        IReadOnlyDictionary<string, DocumentationEntry> documentation,
        List<DiagnosticInfo> diagnostics
    )
    {
        if (entry.AttributeClass!.TypeArguments[0] is not INamedTypeSymbol request) return null;
        var args = Named(entry);
        var apiOperation = Named(request.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.ApiOperationAttribute)));
        var name = Naming.OperationName(request.Name, request.ContainingType?.Name);

        // Response and request kind, from the interface the request implements.
        var (requestKind, response) = MatchKind(request);
        if (requestKind == RequestKind.Infer)
        {
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.ResponseNotFound, location, request.ToDisplayString(), KeryxMediator.Name));
            return null;
        }

        // An operation whose authorization can't be what it says is left out of the host, as an error alone can be turned off.
        var rules = AccessStatements.Rules(request);
        if (!CanAuthorize(args, rules, name, host, hostKind, location, diagnostics)) return null;
        // Nor is one served at another address than the one that was written, which a rule in front of the application may not cover.
        if (!HasAddress(args, apiOperation, name, host, hostKind, location, diagnostics)) return null;

        // A union response: the handler returns the union, the transports carry its value case and answer each error case in their own error
        // shape. Everything below (status, Created, gRPC messages, GraphQL names) is about the value case.
        var dispatchResponse = response;
        UnionModel? union = null;
        ITypeSymbol[] errorCases = [];
        // A stream of unions works per item: value cases are streamed, an error case ends the stream in the transport's error shape.
        if (requestKind is RequestKind.Unary or RequestKind.Stream && UnionResults.TryRead(response, out var unionType, out var cases, out var valueInterface))
        {
            // Every other case is an error case, and one that isn't recognisable as such has no status (LPAD1028).
            var valueCase = UnionResults.ValueCase(cases);
            var errors = new List<UnionCaseModel>();
            // A Problem case stands for each standard problem case, then itself.
            errorCases = [.. cases.Where(c => !SymbolEqualityComparer.IncludeNullability.Equals(c, valueCase))
                                  .SelectMany(UnionResults.Expand)
                                  .Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)];
            foreach (var errorCase in errorCases)
            {
                if (UnionResults.Status(errorCase) is not { } caseStatus)
                {
                    diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.UnionCaseWithoutStatus, location, errorCase.ToDisplayString(), unionType.ToDisplayString(), name, UnionResults.Words));
                    continue;
                }

                errors.Add(
                    new UnionCaseModel(
                        errorCase.Name,
                        errorCase.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(),
                        caseStatus.Status,
                        caseStatus.Grpc,
                        caseStatus.GraphQL,
                        UnionResults.Members(errorCase, documentation),
                        errorCase.ContainingType is { } outerCase ? outerCase.Name + errorCase.Name : null,
                        // A problem travels as the status, its detail and its case name, so it never needs a protobuf-net contract.
                        IsMessage(errorCase) && !UnionResults.IsProblemData(errorCase),
                        UnionResults.ProblemMembers(errorCase),
                        Documentation.Summary(errorCase, documentation)
                    )
                );
            }

            if (errors.Count < errorCases.Length) return null;
            var unionNullable = dispatchResponse!.NullableAnnotation == NullableAnnotation.Annotated || dispatchResponse.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
            union = new UnionModel(unionType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualifiedNullable(), valueInterface, unionNullable, errors.ToEquatableArray());
            response = valueCase;
        }

        // A response, or a union's value case, is void when it's NoContent.
        var isUnit = response is { } && requestKind != RequestKind.Stream && response.Is(KeryxMediator.UnitType);
        if (isUnit) requestKind = RequestKind.Void;

        // An input type that the transport carries instead of the request, converted with Create().
        var input = Type(args, "Input") as INamedTypeSymbol;
        // Create() is declared by the input, or generated for it: LaunchPad's IOptionalTracking<TRequest> inputs get theirs from another
        // generator, whose output this one can't see.
        var generatesCreate = input?.AllInterfaces.Any(i => i is { Name: "IOptionalTracking", Arity: 1 } && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], request)) == true;
        if (input is { } && !generatesCreate && !input.GetMembers("Create").OfType<IMethodSymbol>().Any(m => m is { IsStatic: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public } && SymbolEqualityComparer.Default.Equals(m.ReturnType, request)))
        {
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.InputWithoutCreate, location, input.ToDisplayString(), request.ToDisplayString()));
            return null;
        }

        var wireType = input ?? request;
        var members = ReadMembers(wireType);
        var (inferredVerb, creates, remainder) = Naming.InferVerb(name);
        var verb = Naming.TryParseVerb(String(args, "Verb") ?? String(apiOperation, "Verb"), out var explicitVerb) ? explicitVerb : inferredVerb;
        var hasId = members.Any(m => string.Equals(m.Name, "Id", StringComparison.OrdinalIgnoreCase));
        var explicitRoute = String(args, "Route") ?? String(apiOperation, "Path");
        // gRPC carries the whole request as one message: no route, no query string, so none of the HTTP binding rules apply.
        var isHttp = HostInference.IsHttp(hostKind);
        var route = isHttp ? explicitRoute ?? Constrain(Naming.DefaultPath(remainder, hostNoun, verb, hasId), members) : "";
        // GraphQL: a GET is a query, anything else a mutation, unless [ApiOperation(GraphQLOperation)] says otherwise (Query = 1, Mutation = 2).
        var graphQLIsQuery = Int(apiOperation, "GraphQLOperation") switch
        {
            1 => true,
            2 => false,
            _ => verb == HttpVerb.Get,
        };
        if (!isHttp) verb = HttpVerb.Post;
        var tokens = RouteText.Tokens(route).ToArray();

        var boundMembers = Bind(wireType, members, tokens, verb, isHttp, route, name, location, documentation, diagnostics, out var bindingFailed);
        var canConstruct = boundMembers.All(m => m.ConstructorIndex >= 0 || m.CanAssign || m.CanInit || m.Source == BindingSource.Ignored);
        var hasBody = verb is HttpVerb.Post or HttpVerb.Put or HttpVerb.Patch;
        if (!hasBody && !canConstruct)
        {
            var blocker = boundMembers.First(m => m.ConstructorIndex < 0 && !m.CanAssign && !m.CanInit && m.Source != BindingSource.Ignored);
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.RequestNotConstructible, location, wireType.ToDisplayString(), name, blocker.Name));
            bindingFailed = true;
        }

        var supportsWith = wireType.IsRecord || wireType.IsValueType;
        if (hasBody && !supportsWith)
        {
            foreach (var routeMember in boundMembers.Where(m => m.Source is BindingSource.Route or BindingSource.Header or BindingSource.Service && !m.CanAssign))
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.RequestNotConstructible, location, wireType.ToDisplayString(), name, routeMember.Name));
                bindingFailed = true;
            }
        }

        if (bindingFailed) return null;

        var successStatus = Int(apiOperation, "SuccessStatusCode") is { } status and > 0
            ? status
            : requestKind == RequestKind.Void
                ? 204
                : creates && verb == HttpVerb.Post ? 201 : 200;

        // [Creates(typeof(GetRocket.Request))] on the response: 201 Created, with a Location once the target's operation is found.
        var responseType = response is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } wrapped ? wrapped.TypeArguments[0] : response;
        var createsAttribute = responseType?.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.CreatesAttribute) || a.AttributeClass.Is(KnownNames.CreatesGenericAttribute));
        var createdTarget = AttributeTarget(createsAttribute);
        if (createdTarget is { } && Int(apiOperation, "SuccessStatusCode") is not > 0) successStatus = 201;
        // [Starts<GetLaunchStatus.Request>] on the response: 202 Accepted, with a Location for the operation that reports the work's progress.
        var startsAttribute = responseType?.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.StartsAttribute) || a.AttributeClass.Is(KnownNames.StartsGenericAttribute));
        if (startsAttribute is { } && createsAttribute is { })
        {
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.StartsAndCreates, location, responseType!.ToDisplayString()));
            return null;
        }

        if (AttributeTarget(startsAttribute) is { } startedTarget)
        {
            createdTarget = startedTarget;
            if (Int(apiOperation, "SuccessStatusCode") is not > 0) successStatus = 202;
        }

        if (hostKind == HostKind.GrpcService)
        {
            // protobuf-net needs a contract with ordered members for every user type it carries; primitives are wrapped by the generator.
            // A void operation (Unit included) answers Empty.
            var carriedResponse = requestKind == RequestKind.Void ? null : response is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } n ? n.TypeArguments[0] : response;
            // An error case travels in the case-bin trailer, so one with members needs a contract too.
            var carried = new[] { wireType, carriedResponse }.Concat(errorCases.Where(c => !UnionResults.IsProblemData(c) && !UnionResults.Members(c).IsEmpty));
            foreach (var type in carried.OfType<ITypeSymbol>().Distinct<ITypeSymbol>(SymbolEqualityComparer.Default).Where(NeedsContract))
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.GrpcSerialization, location, type.ToDisplayString()));
            }
        }

        var responseIsNullableValueType = response is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };
        // A nullable union (U?) answers 404 for null, as a nullable value case does.
        var responseNullable = response is { } && ( response.NullableAnnotation == NullableAnnotation.Annotated || responseIsNullableValueType || union is { Nullable: true } );
        var responseNotNull = response is INamedTypeSymbol nullableValue && responseIsNullableValueType
            ? nullableValue.TypeArguments[0]
            : response?.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        // [ETag] on a member of the response: the HTTP servers send it as the ETag header. A stream or a void answer has no single value.
        string? etagMember = null;
        if (responseNotNull is INamedTypeSymbol taggedResponse && requestKind == RequestKind.Unary && ETagMember(taggedResponse) is { } tagged)
        {
            if (EntityTagKindOf(tagged.Type) != EntityTagKind.None)
            {
                etagMember = tagged.Name;
            }
            else
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.EntityTagTypeNotSupported, location, taggedResponse.Name, tagged.Name, "ETag", tagged.Type.ToDisplayString()));
                return null;
            }
        }

        var obsolete = Obsolete(request);
        // [Deprecated] counts only on an [Obsolete] request with valid dates; DeprecatedAnalyzer reports it otherwise (LPAD1052, LPAD1053).
        var (deprecatedOn, sunsetOn, deprecationLink) = obsolete is { } && DeprecatedDates.Find(request) is var (deprecated, _)
                                                        && DeprecatedDates.Values(deprecated) is var dates
                                                        && DeprecatedDates.Problem(dates.Date, dates.Sunset) is null
            ? dates
            : (null, null, null);
        // [RetryAfter] on a member of the response: the HTTP servers send it as the Retry-After header, in seconds.
        string? retryAfterMember = null;
        if (responseNotNull is INamedTypeSymbol retryingResponse && requestKind == RequestKind.Unary && RetryAfterMember(retryingResponse) is { } retrying)
        {
            if (IsSeconds(retrying.Type))
            {
                retryAfterMember = retrying.Name;
            }
            else
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.RetryAfterNotSeconds, location, retryingResponse.Name, retrying.Name, retrying.Type.ToDisplayString()));
                return null;
            }
        }

        // CursorPage<T> or OffsetPage<T>: the HTTP servers link the pages around it, through the request's After or Page member.
        var paging = requestKind == RequestKind.Unary ? PageKindOf(responseNotNull) : PageKind.None;
        var pageParameter = paging == PageKind.None ? null : PageParameter(wireType, boundMembers, paging);

        var responseMembers = ( responseNotNull as INamedTypeSymbol )?.GetMembers()
                                                                   .OfType<IPropertySymbol>()
                                                                   .Where(p => p is { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } })
                                                                   .Select(p => p.Name)
                                                                   .ToEquatableArray() ?? EquatableArray<string>.Empty;
        return new OperationModel(
            name,
            request.FullyQualified(),
            request.ToDisplayString(),
            supportsWith,
            input?.FullyQualified(),
            requestKind,
            response?.FullyQualifiedNullable(),
            responseNotNull?.FullyQualifiedNullable(),
            responseNullable,
            responseIsNullableValueType,
            isUnit,
            responseMembers,
            verb,
            successStatus,
            route,
            tokens.ToEquatableArray(),
            boundMembers.ToEquatableArray(),
            canConstruct,
            String(args, "Summary") ?? String(apiOperation, "Summary") ?? Documentation.Read(request, "summary", documentation),
            String(args, "Description") ?? String(apiOperation, "Description") ?? Documentation.Read(request, "remarks", documentation),
            String(args, "Name") ?? String(apiOperation, "Name") ?? name,
            ( Strings(args, "Tags") ?? Strings(apiOperation, "Tags") ?? [] ).ToEquatableArray(),
            ( Strings(args, "Policy") ?? [] ).ToEquatableArray(),
            ( Strings(args, "Roles") ?? [] ).ToEquatableArray(),
            ( Strings(args, "AuthenticationSchemes") ?? [] ).ToEquatableArray(),
            Bool(args, "AllowAnonymous") ?? false,
            String(args, "Version"),
            createdTarget?.FullyQualified(),
            null,
            EquatableArray<string>.Empty,
            Naming.CamelCase(String(apiOperation, "GraphQLName") ?? String(args, "Name") ?? name),
            graphQLIsQuery,
            // A nested response (CreateRocket.Response) gets its container in front, or every nested Response would be one GraphQL type.
            responseNotNull is INamedTypeSymbol { ContainingType: { } outer } nested ? outer.Name + nested.Name : null,
            // The input type's GraphQL name: a nested one gets its container in front (named explicitly by the server), any other follows
            // HotChocolate's rule of adding Input.
            wireType.ContainingType is { } wireOuter ? wireOuter.Name + wireType.Name : wireType.Name.EndsWith("Input", StringComparison.Ordinal) ? wireType.Name : wireType.Name + "Input",
            wireType.ContainingType is { },
            IsMessage(wireType),
            responseNotNull is { } && IsMessage(responseNotNull),
            IsStructMessage(wireType),
            // A void operation (Unit included) answers Empty: its response isn't carried.
            responseNotNull is { } && requestKind != RequestKind.Void && IsStructMessage(responseNotNull),
            union,
            Documentation.Summary(wireType, documentation),
            responseNotNull is INamedTypeSymbol describedResponse && requestKind != RequestKind.Void && !isUnit ? Documentation.Summary(describedResponse, documentation) : null,
            responseNotNull is INamedTypeSymbol documentedResponse && requestKind != RequestKind.Void && !isUnit
                ? ResponseDescriptions(documentedResponse, documentation)
                : EquatableArray<DescriptionModel>.Empty,
            ETagMember: etagMember,
            IsDeprecated: obsolete is { },
            DeprecationMessage: obsolete?.ConstructorArguments.FirstOrDefault().Value as string,
            StartsWork: startsAttribute is { },
            RetryAfterMember: retryAfterMember,
            Paging: paging,
            PageParameter: pageParameter,
            Audience: Int(args, "Audience") is { } audience && Enum.IsDefined(typeof(OperationAudience), audience) ? (OperationAudience)audience : OperationAudience.Internal,
            DeprecatedOn: deprecatedOn,
            SunsetOn: sunsetOn,
            DeprecationLink: deprecationLink,
            AccessRules: rules.Select(rule => AccessStatements.Model(rule.Attribute)).ToEquatableArray(),
            AllowsAnonymousRequest: rules.IsEmpty && AccessStatements.OpenOf(request) is { },
            ResponseJsonType: ( requestKind == RequestKind.Stream && union is null ? response : responseNotNull )?.FullyQualified(),
            NamesObsolete: new[] { request, wireType, response, dispatchResponse, createdTarget }.Concat(errorCases).Any(type => type is { } && NamesObsolete(type))
        );
    }

    // Whether the host can enforce the authorization settings of an operation, and they don't contradict each other.
    private static bool CanAuthorize(
        Dictionary<string, TypedConstant> args,
        ImmutableArray<Stated> rules,
        string name,
        INamedTypeSymbol host,
        HostKind hostKind,
        LocationInfo? location,
        List<DiagnosticInfo> diagnostics
    )
    {
        var unreadable = UnreadableAuthorization(args).ToArray();
        foreach (var (setting, problem) in unreadable) diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.SettingNotReadable, location, name, setting, host.Name, problem));
        if (unreadable.Length > 0) return false;

        var set = AuthorizationSettings.Where(args.ContainsKey).ToArray();
        var anonymous = Bool(args, "AllowAnonymous") is true ? "together with AllowAnonymous" : AnonymousHost(host, hostKind);
        var contradicts = anonymous is { } && set.Length > 0;
        if (contradicts) diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.AllowAnonymousWithAuthorization, location, name, string.Join(" and ", set), host.Name, anonymous!));
        // The mediator would still refuse, but the endpoint wouldn't, and the application doesn't start with both on one.
        var opensGuarded = anonymous is { } && !rules.IsEmpty;
        if (opensGuarded)
        {
            var opens = Bool(args, "AllowAnonymous") is true ? $"sets AllowAnonymous on {host.Name}" : $"is on {host.Name}, {anonymous}";
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.AllowAnonymousWithAccessRule, location, name, opens, AccessStatements.ShortText(rules[0].Attribute)));
        }

        // HotChocolate authorizes a field against the user its request was authenticated as; it has no scheme of its own.
        var unenforceable = hostKind is HostKind.GraphQLMutation or HostKind.GraphQLQuery && set.Contains("AuthenticationSchemes");
        if (unenforceable) diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.AuthorizationNotEnforceable, location, name, "AuthenticationSchemes", host.Name, hostKind.Describe()));
        return !contradicts && !opensGuarded && !unenforceable;
    }

    /// <summary>
    ///     The authorization settings of an <c>[Operation&lt;T&gt;]</c> or an <c>[EventHost]</c> that would ask for less than they say, and why.
    /// </summary>
    public static IEnumerable<(string Setting, string Problem)> UnreadableAuthorization(IEnumerable<KeyValuePair<string, TypedConstant>> arguments)
    {
        foreach (var argument in arguments)
        {
            if (argument.Key != "AllowAnonymous" && !AuthorizationSettings.Contains(argument.Key)) continue;
            if (Unreadable(argument.Key, argument.Value) is { } problem) yield return (argument.Key, problem);
        }
    }

    /// <summary>What is wrong with a setting whose value the generators don't have.</summary>
    public const string ValueNotReadable = "its value can't be read when the server is generated; use a literal, or a constant that no source generator writes";

    // Why a setting that is there would ask for less than it says, or null. A constant another source generator writes has no value here, though
    // the application compiles; ASP.NET Core takes a blank policy or scheme for its default one, and splits roles and schemes at a comma, which
    // HotChocolate doesn't.
    private static string? Unreadable(string setting, TypedConstant value)
    {
        return value switch
        {
            { Kind: TypedConstantKind.Error } => ValueNotReadable,
            _ when setting == "AllowAnonymous" => value.Value is bool ? null : ValueNotReadable,
            { Kind: not TypedConstantKind.Array } => ValueNotReadable,
            { IsNull: true } or { Values.IsEmpty: true } => "it is empty; say what the caller has to have, or leave the setting out",
            _ when value.Values.Any(v => v.Kind == TypedConstantKind.Error) => ValueNotReadable,
            _ when value.Values.Any(v => string.IsNullOrWhiteSpace(v.Value as string)) => "one of its names is null or blank, which asks for nothing",
            _ when setting != "Policy" && value.Values.Select(v => (string)v.Value!).FirstOrDefault(v => v.Contains(',')) is { } list => $"\"{list}\" has a comma, at which ASP.NET Core splits it; list each name on its own",
            _ => null,
        };
    }

    // ASP.NET Core puts the attributes of a controller's or a gRPC service's class, inherited ones included, on its endpoints, where one that
    // allows anonymous callers wins over every authorization the operation asks for.
    private static string? AnonymousHost(INamedTypeSymbol host, HostKind kind) =>
        kind is HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService
     && AttributesWithInherited(host).FirstOrDefault(a => a.AttributeClass?.AllInterfaces.Any(i => i.Is(KnownNames.AllowAnonymous)) is true) is { AttributeClass: { } attribute }
            ? $"whose class has or inherits [{AttributeName(attribute)}]"
            : null;

    // Whether the settings that decide where a host's operations are served can be read; one that can't would be taken for one that isn't there.
    private static bool HasAddress(INamedTypeSymbol host, HostKind kind, AttributeData? settings, AttributeData[] routes, List<DiagnosticInfo> diagnostics)
    {
        string[] names = kind switch
        {
            HostKind.MinimalApi or HostKind.Controller => ["Group", "RoutePrefix", "Version", "VersionInQueryString"],
            // The group is the name of the service, and with it of the path.
            HostKind.GrpcService => ["Group"],
            HostKind.GrpcProtoService or HostKind.GraphQLMutation or HostKind.GraphQLQuery or HostKind.Unknown => [],
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        var unreadable = names.Where(name => IsUnreadable(Named(settings), name)).ToArray();
        foreach (var name in unreadable) diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.SettingNotReadable, LocationInfo.From(settings!), host.Name, name, "its [OperationHost]", ValueNotReadable));
        var unreadableRoutes = routes.Where(route => Template(route) is null).ToArray();
        foreach (var route in unreadableRoutes)
        {
            var problem = route.AttributeClass.Is(RouteAttribute) ? ValueNotReadable : "the attribute's own code decides it, which can't be read when the server is generated; use [Route]";
            // One of a base class in another assembly has no location.
            var location = LocationInfo.From(route) ?? LocationInfo.From(host);
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.SettingNotReadable, location, host.Name, "the template", $"its [{AttributeName(route.AttributeClass!)}]", problem));
        }

        return unreadable.Length == 0 && unreadableRoutes.Length == 0;
    }

    private const string RouteAttribute = "Microsoft.AspNetCore.Mvc.RouteAttribute";

    // The routes of a controller, as MVC finds them: those of the nearest class that has any. A Group or RoutePrefix on the host itself is nearer
    // than the route of a class it derives from.
    private static AttributeData[] DeclaredRoutes(INamedTypeSymbol host, Dictionary<string, TypedConstant> settings)
    {
        for (var type = host; type is { SpecialType: not SpecialType.System_Object }; type = type.BaseType)
        {
            var routes = type.GetAttributes().Where(a => a.AttributeClass?.AllInterfaces.Any(i => i.Is("Microsoft.AspNetCore.Mvc.Routing.IRouteTemplateProvider")) is true).ToArray();
            if (routes.Length > 0) return routes;
            if (settings.ContainsKey("Group") || settings.ContainsKey("RoutePrefix")) return [];
        }

        return [];
    }

    // The template of a [Route], or null for one that can't be read: C# leaves out an argument it can't bind, and an attribute that derives from
    // [Route] has its template in its own code.
    private static string? Template(AttributeData route) => route.AttributeClass.Is(RouteAttribute) ? route.ConstructorArguments.FirstOrDefault().Value as string : null;

    // The same for an operation, whose own settings win over those of [ApiOperation] on its request.
    private static bool HasAddress(
        Dictionary<string, TypedConstant> args,
        Dictionary<string, TypedConstant> onRequest,
        string name,
        INamedTypeSymbol host,
        HostKind kind,
        LocationInfo? location,
        List<DiagnosticInfo> diagnostics
    )
    {
        (string Setting, string? OnRequest)[] settings = kind switch
        {
            // The audience names the document that describes the operation, as the version does.
            HostKind.MinimalApi or HostKind.Controller => [("Route", "Path"), ("Verb", "Verb"), ("Version", null), ("Audience", null)],
            // The name of the rpc.
            HostKind.GrpcProtoService => [("Name", "Name")],
            // The name of the field, which [ApiOperation] decides first.
            HostKind.GraphQLMutation or HostKind.GraphQLQuery => String(onRequest, "GraphQLName") is { } ? [] : [("Name", "GraphQLName")],
            HostKind.GrpcService or HostKind.Unknown => [],
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        var isReadable = true;
        foreach (var (setting, settingOnRequest) in settings)
        {
            var isOnOperation = IsUnreadable(args, setting);
            var isOnRequest = settingOnRequest is { } && IsUnreadable(onRequest, settingOnRequest) && ( settingOnRequest == "GraphQLName" || String(args, setting) is null );
            if (!isOnOperation && !isOnRequest) continue;
            diagnostics.Add(
                DiagnosticInfo.Create(ApiDiagnostics.SettingNotReadable, location, name, isOnOperation ? setting : settingOnRequest!, isOnOperation ? host.Name : "its request's [ApiOperation]", ValueNotReadable)
            );
            isReadable = false;
        }

        return isReadable;
    }

    private static bool IsUnreadable(Dictionary<string, TypedConstant> args, string name) => args.TryGetValue(name, out var value) && value.Kind == TypedConstantKind.Error;

    // Whether the transport reads the attributes on the host's class (or a class it derives from) that say who may call it, from where or how
    // often.
    private static bool CanAuthorize(INamedTypeSymbol host, HostKind kind, AttributeData[] entries, List<DiagnosticInfo> diagnostics)
    {
        var canAuthorize = true;
        foreach (var (attribute, arguments) in IgnoredAttributes(host, kind, entries))
        {
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.HostAuthorizationIgnored, LocationInfo.From(attribute), arguments));
            canAuthorize = false;
        }

        return canAuthorize;
    }

    /// <summary>
    ///     The attributes of a host that say who may call it, from where or how often, and that its transport never reads, each with the
    ///     arguments of the message of <see cref="ApiDiagnostics.HostAuthorizationIgnored" />.
    /// </summary>
    public static IEnumerable<(AttributeData Attribute, string[] Arguments)> IgnoredAttributes(INamedTypeSymbol host, HostKind kind, AttributeData[] entries)
    {
        foreach (var attribute in AttributesWithInherited(host).Concat(HookAttributes(host, kind, entries)))
        {
            var ignored = HostAttributes.Ignored(attribute, kind);
            if (ignored is IgnoredAttribute.None) continue;
            yield return (attribute, [AttributeName(attribute.AttributeClass!), host.Name, $"{host.Name} is a {kind.Describe()} host", Instead(ignored, host, kind)]);
        }

        if (kind is not ( HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService )) yield break;

        // MVC and gRPC read what the class inherits, which an attribute can say it isn't ([Host], [DisableCors]). One the class has itself is its
        // own, and its [EnableCors] takes the place of a [DisableCors] it wouldn't inherit.
        var seen = new HashSet<ISymbol?>(host.GetAttributes().Select(a => a.AttributeClass), SymbolEqualityComparer.Default);
        var enablesCors = EnablesCors(host);
        for (var type = host.BaseType; type is { SpecialType: not SpecialType.System_Object }; type = type.BaseType)
        {
            foreach (var attribute in type.GetAttributes())
            {
                // What the attribute would do if nothing read it, as nothing does here. One the transport never reads at all is reported above.
                if (HostAttributes.Ignored(attribute, HostKind.MinimalApi) is IgnoredAttribute.None or IgnoredAttribute.Anonymous
                 || HostAttributes.Ignored(attribute, kind) is not IgnoredAttribute.None
                 || HostAttributes.IsInherited(attribute.AttributeClass!)
                 || enablesCors && HostAttributes.Ignored(attribute, HostKind.MinimalApi) is IgnoredAttribute.NoCors
                 || !seen.Add(attribute.AttributeClass))
                {
                    continue;
                }

                yield return (attribute, [AttributeName(attribute.AttributeClass!), type.Name, $"{host.Name} doesn't inherit it", $"put it on {host.Name} itself"]);
            }

            enablesCors |= EnablesCors(type);
        }
    }

    private static bool EnablesCors(INamedTypeSymbol type) => type.GetAttributes().Any(a => HostAttributes.Ignored(a, HostKind.MinimalApi) is IgnoredAttribute.Cors);

    // The Configure{Operation} hooks of a Minimal API host are methods only the generated code calls, so nothing reads their attributes. A handler
    // the application wrote in the same class is one it maps itself, and ASP.NET Core reads that one's.
    private static IEnumerable<AttributeData> HookAttributes(INamedTypeSymbol host, HostKind kind, AttributeData[] entries) =>
        kind is not HostKind.MinimalApi
            ? []
            : entries.Select(e => e.AttributeClass!.TypeArguments[0])
                     .Select(request => $"Configure{Naming.OperationName(request.Name, request.ContainingType?.Name)}")
                     .Distinct()
                     .SelectMany(name => host.GetMembers(name))
                     .SelectMany(hook => hook.GetAttributes());

    private static string Instead(IgnoredAttribute ignored, INamedTypeSymbol host, HostKind kind)
    {
        const string checkToken = "with IAntiforgery.IsRequestValidAsync(...)";
        var isGraphQL = kind is HostKind.GraphQLMutation or HostKind.GraphQLQuery;
        var map = isGraphQL ? "MapGraphQL()" : $"Map{host.Name}()";
        return ignored switch
        {
            IgnoredAttribute.HostName => $"call RequireHost(...) on what {map} returns",
            IgnoredAttribute.Cors => $"call RequireCors(...) on what {map} returns",
            IgnoredAttribute.NoCors => $"call WithMetadata(new DisableCorsAttribute()) on what {map} returns",
            IgnoredAttribute.RateLimiting => $"call RequireRateLimiting(...) on what {map} returns",
            IgnoredAttribute.NoRateLimiting => $"call DisableRateLimiting() on what {map} returns",
            IgnoredAttribute.Antiforgery when kind is HostKind.MinimalApi => $"check the token in an endpoint filter, {checkToken}: call AddEndpointFilter(...) on the group that {map} returns",
            IgnoredAttribute.Antiforgery when isGraphQL => $"check the token in a middleware that runs before {map}, {checkToken}",
            IgnoredAttribute.Antiforgery => "remove it, as another site can only make a browser call a gRPC service where CORS allows it",
            IgnoredAttribute.Anonymous => "remove it, or set AllowAnonymous = true on each operation that lets everyone in",
            IgnoredAttribute.Authorization when kind is HostKind.MinimalApi => $"authorize the group that Map{host.Name}() returns with RequireAuthorization(...), or each operation with Policy, Roles or AuthenticationSchemes",
            IgnoredAttribute.Authorization when isGraphQL => "authorize each operation with Policy or Roles, or use HotChocolate's own [Authorize], which applies to the whole Mutation type",
            IgnoredAttribute.Authorization => "use ASP.NET Core's [Authorize]",
            IgnoredAttribute.None => throw new ArgumentOutOfRangeException(nameof(ignored)),
            _ => throw new ArgumentOutOfRangeException(nameof(ignored)),
        };
    }

    /// <summary>The name of an attribute as it is written: without its Attribute suffix.</summary>
    public static string AttributeName(INamedTypeSymbol attribute) =>
        attribute.Name.EndsWith("Attribute", StringComparison.Ordinal) ? attribute.Name[..^"Attribute".Length] : attribute.Name;

    private static IEnumerable<AttributeData> AttributesWithInherited(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes()) yield return attribute;
        }
    }

    private static readonly string[] AuthorizationSettings = ["Policy", "Roles", "AuthenticationSchemes"];

    // [Obsolete] on the request, or on a type it is nested in (GetRocket.Request in an obsolete GetRocket warns as well): the operation is
    // deprecated.
    /// <summary>The <c>[Obsolete]</c> on a type or the nearest type it is nested in.</summary>
    public static AttributeData? Obsolete(INamedTypeSymbol request)
    {
        for (ITypeSymbol? type = request; type is { }; type = type.ContainingType)
        {
            if (type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.ObsoleteAttribute)) is { } obsolete) return obsolete;
        }

        return null;
    }

    // Whether a server that names a type and its members gets the compiler's obsolete warnings: too often does no harm, as they are only
    // turned off in the generated file.
    private static bool NamesObsolete(ITypeSymbol type) =>
        MentionsObsolete(type)
     || SelfAndBases(type).SelectMany(t => t.GetMembers()).Any(member => IsObsolete(member) || member is IPropertySymbol property && MentionsObsolete(property.Type))
     || type is INamedTypeSymbol named && named.TypeArguments.Any(NamesObsolete);

    private static bool MentionsObsolete(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => MentionsObsolete(array.ElementType),
            INamedTypeSymbol named => Obsolete(named) is { } || named.TypeArguments.Any(MentionsObsolete),
            _ => false,
        };

    private static IEnumerable<ITypeSymbol> SelfAndBases(ITypeSymbol type)
    {
        for (var current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType) yield return current;
    }

    private static bool IsObsolete(ISymbol symbol) => symbol.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ObsoleteAttribute));

    private static (RequestKind Kind, ITypeSymbol? Response) MatchKind(INamedTypeSymbol request)
    {
        foreach (var kind in KeryxMediator.Requests)
        {
            var match = request.AllInterfaces.FirstOrDefault(i => i.Is(kind.MetadataName));
            if (match is null) continue;
            var response = match.Arity > kind.ResponseTypeArgumentIndex ? match.TypeArguments[kind.ResponseTypeArgumentIndex] : null;
            return ((RequestKind)(int)kind.Shape, response);
        }

        return (RequestKind.Infer, null);
    }

    private sealed record RawMember(string Name, ITypeSymbol Type, bool CanAssign, bool CanInit, int ConstructorIndex, ImmutableArray<AttributeData> Attributes, IPropertySymbol Symbol);

    // Helpers for the loops in this file, so no loop body runs LINQ itself.
    // Two operations of different versions are told apart by their version, in the path or the query string.
    private static IEnumerable<int[]> DuplicateRoutes(List<OperationModel> operations, HostKind kind, string? hostVersion) =>
        !HostInference.IsHttp(kind)
            ? []
            : Enumerable.Range(0, operations.Count)
                        .GroupBy(i => (operations[i].Verb, Route: NormalizeRoute(operations[i].Route), Version: operations[i].Version ?? hostVersion), static (_, same) => same.ToArray())
                        .Where(static same => same.Length > 1);

    private static IEnumerable<IPropertySymbol> NewProperties(INamedTypeSymbol type, List<IPropertySymbol> properties) =>
        type.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(p => p is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } } && p.Name != "EqualityContract")
            .Where(p => properties.All(existing => existing.Name != p.Name));

    // The first public property of a response, its base types included, that carries [ETag].
    private static IPropertySymbol? ETagMember(INamedTypeSymbol response) =>
        ReadMembers(response).Select(m => m.Symbol).FirstOrDefault(p => p.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ETagAttribute)));

    // The first public property of a response, its base types included, that carries [RetryAfter].
    private static IPropertySymbol? RetryAfterMember(INamedTypeSymbol response) =>
        ReadMembers(response).Select(m => m.Symbol).FirstOrDefault(p => p.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.RetryAfterAttribute)));

    // A whole number of seconds the servers send as a long, or a TimeSpan, either of them nullable.
    private static bool IsSeconds(ITypeSymbol type)
    {
        var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return value.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_Byte or SpecialType.System_SByte
            || value.ToDisplayString() == "System.TimeSpan";
    }

    private static PageKind PageKindOf(ITypeSymbol? response) =>
        response is INamedTypeSymbol { IsGenericType: true } page
            ? page.OriginalDefinition.Is(KnownNames.CursorPage) ? PageKind.Cursor : page.OriginalDefinition.Is(KnownNames.OffsetPage) ? PageKind.Offset : PageKind.None
            : PageKind.None;

    // The query string name of the member that says which page to answer: the one that implements ICursorPageRequest.After or
    // IOffsetPageRequest.Page, else the member of that name; "after" or "page" when the request has neither.
    private static string PageParameter(INamedTypeSymbol request, List<MemberModel> members, PageKind paging)
    {
        var (contract, name) = paging == PageKind.Cursor ? (KnownNames.CursorPageRequest, "After") : (KnownNames.OffsetPageRequest, "Page");
        var implemented = request.AllInterfaces.FirstOrDefault(i => i.Is(contract))?.GetMembers(name).FirstOrDefault() is { } declared
            ? request.FindImplementationForInterfaceMember(declared)?.Name
            : null;
        var member = members.FirstOrDefault(m => m.Source == BindingSource.Query && m.Name == implemented)
                  ?? members.FirstOrDefault(m => m.Source == BindingSource.Query && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
        return member?.WireName ?? Naming.CamelCase(name);
    }

    // The request type of [Creates]/[Starts]: the generic attribute's type argument, or the Type the other one is given.
    private static ITypeSymbol? AttributeTarget(AttributeData? attribute) =>
        attribute?.AttributeClass is { IsGenericType: true } generic ? generic.TypeArguments[0] : attribute?.ConstructorArguments.FirstOrDefault().Value as ITypeSymbol;

    private static string?[] AttributeNames(RawMember member) => [.. member.Attributes.Select(a => a.AttributeClass?.ToDisplayString())];

    private static string? RouteToken(string[] tokens, string name) => tokens.FirstOrDefault(t => string.Equals(t, name, StringComparison.OrdinalIgnoreCase));

    // The attributes that say which header or query string value a member is bound from. Another one with a Name, such as [Display], doesn't.
    private static AttributeData[] NamingAttributes(RawMember member, BindingSource source)
    {
        string[] names = source is BindingSource.Header ? [KnownNames.ApiHeaderAttribute, "Microsoft.AspNetCore.Mvc.FromHeaderAttribute"]
            : source is BindingSource.Query ? [KnownNames.ApiQueryAttribute, "Microsoft.AspNetCore.Mvc.FromQueryAttribute"]
            : [];
        return [.. member.Attributes.Where(a => a.AttributeClass is { } attribute && names.Contains(attribute.MetadataName()))];
    }

    private static string? WireName(AttributeData[] naming) => naming.Select(a => String(Named(a), "Name")).FirstOrDefault(n => n is { });

    private static RawMember? MemberFor(List<RawMember> members, string token) =>
        members.FirstOrDefault(m => string.Equals(m.Name, token, StringComparison.OrdinalIgnoreCase));

    // The documented public properties of a response type, by their camel-cased JSON names.
    private static EquatableArray<DescriptionModel> ResponseDescriptions(INamedTypeSymbol type, IReadOnlyDictionary<string, DocumentationEntry> documentation) =>
        ReadMembers(type)
           .Select(m => Documentation.Summary(m.Symbol, documentation) is { } summary ? new DescriptionModel(Naming.CamelCase(m.Name), summary) : null)
           .OfType<DescriptionModel>()
           .ToEquatableArray();

    private static List<RawMember> ReadMembers(INamedTypeSymbol type)
    {
        var properties = new List<IPropertySymbol>();
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            properties.AddRange(NewProperties(current, properties));
        }

        // The public constructor with the most parameters that all map to members (a record's primary constructor).
        var constructor = type.InstanceConstructors
                              .Where(c => c.DeclaredAccessibility == Accessibility.Public)
                              .Where(c => c.Parameters.All(p => properties.Any(m => string.Equals(m.Name, p.Name, StringComparison.OrdinalIgnoreCase))))
                              .OrderByDescending(c => c.Parameters.Length)
                              .FirstOrDefault();
        return [.. properties
              .Select(
                   p => new RawMember(
                       p.Name,
                       p.Type,
                       p.SetMethod is { IsInitOnly: false, DeclaredAccessibility: Accessibility.Public },
                       p.SetMethod is { IsInitOnly: true, DeclaredAccessibility: Accessibility.Public },
                       constructor is null ? -1 : constructor.Parameters.IndexOf(constructor.Parameters.FirstOrDefault(c => string.Equals(c.Name, p.Name, StringComparison.OrdinalIgnoreCase))!),
                       p.GetAttributes(),
                       p
                   )
               )];
    }

    private static List<MemberModel> Bind(
        INamedTypeSymbol wireType,
        List<RawMember> members,
        string[] tokens,
        HttpVerb verb,
        bool isHttp,
        string route,
        string operationName,
        LocationInfo? location,
        IReadOnlyDictionary<string, DocumentationEntry> documentation,
        List<DiagnosticInfo> diagnostics,
        out bool failed
    )
    {
        failed = false;
        var hasBody = verb is HttpVerb.Post or HttpVerb.Put or HttpVerb.Patch;
        foreach (var token in tokens.Where(t => members.All(m => !string.Equals(m.Name, t, StringComparison.OrdinalIgnoreCase))))
        {
            diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.RouteTokenWithoutMember, location, route, operationName, token, wireType.ToDisplayString()));
            failed = true;
        }

        var result = new List<MemberModel>();
        foreach (var member in members)
        {
            var attribute = AttributeNames(member);
            var token = RouteToken(tokens, member.Name);
            // [IfMatch] is the If-Match header, read as an entity tag: its text is bound as a string, then converted to the member's type.
            var isEntityTag = Has(attribute, KnownNames.IfMatchAttribute);
            var (entityTagType, entityTagCount) = isEntityTag ? EntityTagsOf(member.Type) : (member.Type, EntityTagCount.One);
            var entityTag = isEntityTag ? EntityTagKindOf(entityTagType) : EntityTagKind.None;
            if (isEntityTag && entityTag == EntityTagKind.None)
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.EntityTagTypeNotSupported, location, wireType.Name, member.Name, "IfMatch", member.Type.ToDisplayString()));
                failed = true;
                continue;
            }

            // [IdempotencyKey] is the Idempotency-Key header. A key that isn't a string is LPAD1049, reported where the request is declared
            // (foundation/src/Analyzers/Idempotency): over HTTP it binds as any other header.
            var isIdempotencyKey = Has(attribute, KnownNames.IdempotencyKeyAttribute);
            // An explicit attribute wins; then a route token; then the verb decides between body and query.
            var source = Has(attribute, KnownNames.ApiIgnoreAttribute) ? BindingSource.Ignored
                : Has(attribute, KnownNames.ApiServiceAttribute, "Microsoft.AspNetCore.Mvc.FromServicesAttribute") ? BindingSource.Service
                : isEntityTag || isIdempotencyKey || Has(attribute, KnownNames.ApiHeaderAttribute, "Microsoft.AspNetCore.Mvc.FromHeaderAttribute") ? BindingSource.Header
                : Has(attribute, KnownNames.ApiBodyAttribute, "Microsoft.AspNetCore.Mvc.FromBodyAttribute") ? BindingSource.Body
                : Has(attribute, KnownNames.ApiRouteAttribute, "Microsoft.AspNetCore.Mvc.FromRouteAttribute") || token is { } ? BindingSource.Route
                : Has(attribute, KnownNames.ApiQueryAttribute, "Microsoft.AspNetCore.Mvc.FromQueryAttribute") ? BindingSource.Query
                : hasBody ? BindingSource.Body : BindingSource.Query;
            var naming = isEntityTag || isIdempotencyKey ? [] : NamingAttributes(member, source);
            // Bound from a header of another name, a value that only a gateway sets would be the caller's to say.
            if (isHttp && naming.FirstOrDefault(a => IsUnreadable(Named(a), "Name")) is { } unreadable)
            {
                diagnostics.Add(
                    DiagnosticInfo.Create(ApiDiagnostics.SettingNotReadable, location, operationName, $"the Name of [{AttributeName(unreadable.AttributeClass!)}]", $"{wireType.Name}.{member.Name}", ValueNotReadable)
                );
                failed = true;
            }

            var wireName = isEntityTag ? "If-Match" : isIdempotencyKey ? "Idempotency-Key" : WireName(naming) ?? Naming.CamelCase(member.Name);
            if (source == BindingSource.Route && token is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(ApiDiagnostics.RouteMemberNotInRoute, location, wireType.Name, member.Name, route, Naming.CamelCase(member.Name)));
                failed = true;
            }

            if (source == BindingSource.Route && token is { }) wireName = token;
            var (isSimple, isCollection) = isEntityTag ? (true, false) : Classify(member.Type, source == BindingSource.Query);
            if (source is BindingSource.Route or BindingSource.Query or BindingSource.Header && !isSimple)
            {
                var where = source == BindingSource.Route ? "route" : source == BindingSource.Header ? "headers" : "query string";
                var descriptor = IsComplex(member.Type) ? ApiDiagnostics.ComplexMemberNotBindable : ApiDiagnostics.MemberNotParsable;
                diagnostics.Add(DiagnosticInfo.Create(descriptor, location, wireType.Name, member.Name, member.Type.ToDisplayString(), where));
                failed = true;
            }

            // A reference type whose nullability is unknown (#nullable disable) may be null, so its entity tag is optional, not required.
            var isNullable = member.Type.NullableAnnotation == NullableAnnotation.Annotated
             || member.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
             || isEntityTag && member.Type.IsReferenceType && member.Type.NullableAnnotation == NullableAnnotation.None;
            // An entity tag's header is bound as text whatever the member's type, so the OpenAPI document describes it as a string. It is bound
            // as optional text even for a member that isn't nullable: the server answers 428, not the binder's 400, when it is missing.
            result.Add(
                new MemberModel(
                    member.Name,
                    wireName,
                    isEntityTag ? "string?" : member.Type.FullyQualifiedNullable(),
                    isEntityTag ? "string" : member.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(),
                    source,
                    isNullable,
                    isCollection,
                    member.CanAssign,
                    member.CanInit,
                    member.ConstructorIndex,
                    isEntityTag ? ParseKind.String
                    : source is BindingSource.Route or BindingSource.Query or BindingSource.Header ? ParseKindOf(Element(member.Type))
                    : ParseKind.None,
                    isEntityTag ? "string"
                    : source is BindingSource.Route or BindingSource.Query or BindingSource.Header ? Element(member.Type).WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified()
                    : null,
                    source is BindingSource.Service or BindingSource.Ignored ? EquatableArray<SchemaRuleModel>.Empty : SchemaRules.Read(member.Attributes),
                    source is BindingSource.Service or BindingSource.Ignored ? null : Documentation.Summary(member.Symbol, documentation),
                    entityTag,
                    isEntityTag ? EntityTagType(entityTagType).WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified() : null,
                    entityTagCount,
                    isCollection && HasNullableItems(member.Type),
                    member.Type.IsReferenceType && !isNullable
                )
            );
        }

        return result;
    }

    // A default route's tokens get the constraint of their member's type ({id:guid}), as hand-written routes usually do; a strong ID
    // (or any type with a Value) counts as the type of its Value. Routes written by the user are left as they are.
    private static string Constrain(string route, List<RawMember> members)
    {
        foreach (var token in RouteText.Tokens(route).ToArray())
        {
            var member = MemberFor(members, token);
            if (member is null || RouteConstraint(member.Type) is not { } constraint) continue;
            route = route.Replace("{" + token + "}", "{" + token + ":" + constraint + "}");
        }

        return route;
    }

    private static string? RouteConstraint(ITypeSymbol type)
    {
        var underlying = Element(type);
        var value = underlying.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault(p => p is { IsStatic: false, DeclaredAccessibility: Accessibility.Public });
        var constraint = BuiltInConstraint(underlying);
        return constraint ?? ( value is { } && underlying.SpecialType == SpecialType.None ? BuiltInConstraint(value.Type) : null );
    }

    // A table, not a switch over SpecialType: the repository's IDE0072 fixer would fill a partial switch with throwing arms.
    private static readonly Dictionary<SpecialType, string> Constraints = new()
    {
        [SpecialType.System_Int32] = "int",
        [SpecialType.System_Int64] = "long",
        [SpecialType.System_Boolean] = "bool",
        [SpecialType.System_Decimal] = "decimal",
        [SpecialType.System_Double] = "double",
        [SpecialType.System_Single] = "float",
        [SpecialType.System_DateTime] = "datetime",
    };

    private static string? BuiltInConstraint(ITypeSymbol type) =>
        Constraints.TryGetValue(type.SpecialType, out var constraint) ? constraint : type.ToDisplayString() == "System.Guid" ? "guid" : null;

    // A class protobuf-net.Grpc can use as a message as it is; anything else (structs, primitives, strings) is wrapped by the generator.
    private static bool IsMessage(ITypeSymbol type) => type is INamedTypeSymbol { TypeKind: TypeKind.Class, SpecialType: SpecialType.None, IsAbstract: false };

    // A user struct: wrapped in Message<T> for protobuf-net.Grpc, but on the wire as the struct itself (a surrogate).
    private static bool IsStructMessage(ITypeSymbol type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None, IsGenericType: false } named
     && named.ContainingNamespace?.ToDisplayString() is not "System" && !named.ContainingNamespace!.ToDisplayString().StartsWith("System.", StringComparison.Ordinal);

    private static bool NeedsContract(ITypeSymbol type) =>
        type is INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct } named
     && named.ContainingNamespace?.ToDisplayString() is not ( "System" or "System.Collections.Generic" )
     && !named.GetAttributes().Any(a => a.AttributeClass.Is("System.Runtime.Serialization.DataContractAttribute") || a.AttributeClass.Is("ProtoBuf.ProtoContractAttribute"));

    private static bool Has(string?[] attributes, params string[] names) => attributes.Any(a => a is { } && names.Any(n => a == n || a == n.Replace("`1", "")));

    // The type a single route, query or header value parses to: the element of an array, the underlying type of a Nullable<T>.
    private static ITypeSymbol Element(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) type = array.ElementType;
        return type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
    }

    // A list of entity tags takes every one of If-Match: an array, or a type a List<T> can be assigned to. A byte[] is one entity tag, and a list
    // of a Nullable<T> has a value that is none, so it stays a type that can't be an entity tag.
    private static (ITypeSymbol Type, EntityTagCount Count) EntityTagsOf(ITypeSymbol type)
    {
        var (item, count) = type switch
        {
            IArrayTypeSymbol { Rank: 1, ElementType: var element } => (element, EntityTagCount.Array),
            INamedTypeSymbol { TypeArguments: [var argument] } named when named.OriginalDefinition.Is("System.Collections.Generic.List`1")
                                                                      || named.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T
                                                                             or SpecialType.System_Collections_Generic_ICollection_T
                                                                             or SpecialType.System_Collections_Generic_IList_T
                                                                             or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
                                                                             or SpecialType.System_Collections_Generic_IReadOnlyList_T => (argument, EntityTagCount.List),
            _ => (type, EntityTagCount.One),
        };
        // The bytes of a list are no entity tags of their own (a byte[] is one, in base 64), and an entity tag among others is never null.
        return item.SpecialType == SpecialType.System_Byte || item.NullableAnnotation == NullableAnnotation.Annotated ? (type, EntityTagCount.One) : (item, count);
    }

    // The type an entity tag member converts to: the underlying type of a Nullable<T>, a byte[] as it is.
    private static ITypeSymbol EntityTagType(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;

    // An entity tag member is a string, a byte[] (base 64) or a type that is both ISpanParsable<T> and ISpanFormattable (invariant culture).
    private static EntityTagKind EntityTagKindOf(ITypeSymbol type)
    {
        type = EntityTagType(type);
        if (type.SpecialType == SpecialType.System_String) return EntityTagKind.String;
        if (type is IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Byte }) return EntityTagKind.Bytes;
        var parsable = type.AllInterfaces.Any(
            i => i.Is("System.ISpanParsable`1") && SymbolEqualityComparer.Default.Equals(i.TypeArguments[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated), type.WithNullableAnnotation(NullableAnnotation.NotAnnotated))
        );
        return !parsable || !type.AllInterfaces.Any(i => i.Is("System.ISpanFormattable"))
            ? EntityTagKind.None
            : type.IsValueType ? EntityTagKind.Value : EntityTagKind.Object;
    }

    private static ParseKind ParseKindOf(ITypeSymbol type) => type switch
    {
        { SpecialType: SpecialType.System_String } => ParseKind.String,
        { TypeKind: TypeKind.Enum } => ParseKind.Enum,
        _ when type.Is("System.Uri") => ParseKind.Uri,
        _ when type.AllInterfaces.FirstOrDefault(i => i.Is("System.IParsable`1")) is { } parsable => ImplementsExplicitly(type, parsable) ? ParseKind.ParsableExplicitly : ParseKind.Parsable,
        _ when TryParseMethods(type).Any(m => m.Parameters.Length == 3 && m.Parameters[1].Type.Is("System.IFormatProvider")) => ParseKind.TryParseWithProvider,
        _ when TryParseMethods(type).Any(m => m.Parameters.Length == 2 && m.Parameters[1].RefKind == RefKind.Out) => ParseKind.TryParse,
        _ => ParseKind.None,
    };

    // bool, char and any type that says `static bool IParsable<T>.TryParse(...)`: the method is the interface's only, not one of the type itself.
    private static bool ImplementsExplicitly(ITypeSymbol type, INamedTypeSymbol parsable) =>
        parsable.GetMembers("TryParse").FirstOrDefault() is { } declared
     && type.FindImplementationForInterfaceMember(declared) is IMethodSymbol { MethodKind: MethodKind.ExplicitInterfaceImplementation };

    // An array of a Nullable<T>, one of whose values may be empty.
    private static bool HasNullableItems(ITypeSymbol type) =>
        type is IArrayTypeSymbol { ElementType: INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } };

    // Static bool TryParse(string, ...) methods.
    private static IEnumerable<IMethodSymbol> TryParseMethods(ITypeSymbol type) =>
        type.GetMembers("TryParse")
            .OfType<IMethodSymbol>()
            .Where(m => m.IsStatic && m.ReturnType.SpecialType == SpecialType.System_Boolean && m.Parameters.Length > 0 && m.Parameters[0].Type.SpecialType == SpecialType.System_String);

    private static (bool Simple, bool Collection) Classify(ITypeSymbol type, bool allowCollection)
    {
        if (IsSimple(type)) return (true, false);
        if (allowCollection && type is IArrayTypeSymbol { ElementType: var element } && IsSimple(element)) return (true, true);
        return (false, false);
    }

    private static bool IsComplex(ITypeSymbol type) => type.TypeKind is TypeKind.Class or TypeKind.Interface && type.SpecialType != SpecialType.System_String || type is IArrayTypeSymbol;

    private static bool IsSimple(ITypeSymbol type) => type switch
    {
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable => IsSimple(nullable.TypeArguments[0]),
        { SpecialType: >= SpecialType.System_Boolean and <= SpecialType.System_String or SpecialType.System_DateTime } => true,
        { TypeKind: TypeKind.Enum } => true,
        _ => type.MetadataName() is "System.Guid" or "System.DateTimeOffset" or "System.DateOnly" or "System.TimeOnly" or "System.TimeSpan" or "System.Uri" or "System.Version"
         || type.AllInterfaces.Any(i => i.Is("System.IParsable`1"))
         || TryParseMethods(type).Any(m => m.Parameters.Length is 2 or 3 && m.Parameters[^1].RefKind == RefKind.Out),
    };

    private static string NormalizeRoute(string route) => string.Join("/", route.Trim('/').Split('/').Select(s => s.StartsWith("{", StringComparison.Ordinal) ? "{}" : s.ToLowerInvariant()));

    private static Dictionary<string, TypedConstant> Named(AttributeData? attribute) => attribute is null ? [] : AttributeSettings.Of(attribute);

    private static string? String(Dictionary<string, TypedConstant> args, string name) => args.TryGetValue(name, out var v) ? v.Value as string : null;

    private static bool? Bool(Dictionary<string, TypedConstant> args, string name) => args.TryGetValue(name, out var v) && v.Value is bool b ? b : null;

    private static int? Int(Dictionary<string, TypedConstant> args, string name) => args.TryGetValue(name, out var v) && v.Value is int i ? i : null;

    private static ITypeSymbol? Type(Dictionary<string, TypedConstant> args, string name) => args.TryGetValue(name, out var v) ? v.Value as ITypeSymbol : null;

    private static string[]? Strings(Dictionary<string, TypedConstant> args, string name) =>
        args.TryGetValue(name, out var v) && v.Kind == TypedConstantKind.Array ? [.. v.Values.Select(x => x.Value).OfType<string>()] : null;
}
