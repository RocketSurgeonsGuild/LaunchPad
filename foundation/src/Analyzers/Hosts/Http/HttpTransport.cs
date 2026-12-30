using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Http;

/// <summary>What an HTTP server needs of its operations: their address, how a request is bound, and the status and headers of an answer.</summary>
/// <param name="kinds">Minimal API, controllers or both, whose operations have the same addresses.</param>
internal sealed class HttpTransport(params HostKind[] kinds) : Transport<HttpHost, HttpOperation>
{
    public static HttpTransport MinimalApi { get; } = new(HostKind.MinimalApi);

    public static HttpTransport Controllers { get; } = new(HostKind.Controller);

    /// <summary>The hosts of both kinds, for what an application has once, such as its OpenAPI documents.</summary>
    public static HttpTransport All { get; } = new(HostKind.MinimalApi, HostKind.Controller);

    public override bool Serves(HostKind kind) => kinds.Contains(kind);

    public override bool CanReadAddress(HostContext host)
    {
        var hasSettings = AddressReader.CanRead(host, ["Group", "RoutePrefix", "Version", "VersionInQueryString"]);
        return AddressReader.CanReadRoutes(host, Routes(host)) && hasSettings;
    }

    // The audience names the document that describes the operation, as the version does.
    public override bool CanReadAddress(OperationContext operation) => AddressReader.CanRead(operation, [("Route", "Path"), ("Verb", "Verb"), ("Version", null), ("Audience", null)]);

    public override OperationAddress Address(OperationContext operation, List<TypeMember> members) => AddressReader.Read(operation, members);

    public override HttpOperation Operation(OperationRead read)
    {
        var (args, onRequest, response, documentation) = (read.Operation.Settings, read.Operation.OnRequest, read.Response, read.Operation.Host.Documentation);
        var address = read.Address!;
        var isVoid = response.Kind == MediatorRequestShape.Void;
        var described = isVoid ? null : response.NotNull as INamedTypeSymbol;
        var (paging, pageParameter) = ResponseReader.Paging(response, read.WireType, read.Binding.Members);
        var (deprecatedOn, sunsetOn, deprecationLink) = Deprecated(read);
        return new(read)
        {
            Verb = address.Verb,
            SuccessStatusCode = onRequest.Number("SuccessStatusCode") is { } status and > 0 ? status : SuccessStatus(address, read.Target, isVoid),
            Route = address.Route,
            RouteTokens = address.Tokens.ToEquatableArray(),
            Members = read.Binding.Members.ToEquatableArray(),
            RequestSupportsWith = read.Binding.SupportsWith,
            EndpointName = args.Text("Name") ?? onRequest.Text("Name") ?? read.Operation.Name,
            Tags = ( args.Texts("Tags") ?? onRequest.Texts("Tags") ?? [] ).ToEquatableArray(),
            Version = args.Text("Version"),
            Audience = args.Number("Audience") is { } audience && Enum.IsDefined(typeof(OperationAudience), audience) ? (OperationAudience)audience : OperationAudience.Internal,
            CreatedLocationRequest = read.Target.Request?.FullyQualified(),
            ResponseMembers = ( response.NotNull as INamedTypeSymbol )?.GetMembers()
                                                                     .OfType<IPropertySymbol>()
                                                                     .Where(p => p is { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } })
                                                                     .Select(p => p.Name)
                                                                     .ToEquatableArray() ?? EquatableArray<string>.Empty,
            StartsWork = read.Target.StartsWork,
            ETagMember = read.Headers.ETag,
            RetryAfterMember = read.Headers.RetryAfter,
            Paging = paging,
            PageParameter = pageParameter,
            DeprecatedOn = deprecatedOn,
            SunsetOn = sunsetOn,
            DeprecationLink = deprecationLink,
            WireSummary = Documentation.Summary(read.WireType, documentation),
            ResponseSummary = described is { } ? Documentation.Summary(described, documentation) : null,
            ResponseDescriptions = described is { } ? ResponseReader.Descriptions(described, documentation) : EquatableArray<DescriptionModel>.Empty,
            ResponseJsonType = ( response is { Kind: MediatorRequestShape.Stream, Union: null } ? response.Value : response.NotNull )?.FullyQualified(),
        };
    }

    private static int SuccessStatus(OperationAddress address, ResponseTarget target, bool isVoid) =>
        target.Request is { }
            ? target.StartsWork ? 202 : 201
            : isVoid ? 204 : address is { Creates: true, Verb: HttpVerb.Post } ? 201 : 200;

    // [Deprecated] counts only on an [Obsolete] request with valid dates; DeprecatedAnalyzer reports it otherwise (LPAD1052, LPAD1053).
    private static (string? Date, string? Sunset, string? Link) Deprecated(OperationRead read) =>
        read.Shared.IsDeprecated
     && DeprecatedDates.Find(read.Operation.Request) is var (deprecated, _)
     && DeprecatedDates.Values(deprecated) is var dates
     && DeprecatedDates.Problem(dates.Date, dates.Sunset) is null
            ? dates
            : (null, null, null);

    // LPAD1008 for a verb and route two operations of the host have.
    public override void CheckOperations(HostContext host, List<(HttpOperation Operation, LocationInfo Location)> operations)
    {
        var version = host.Settings.Text("Version");
        foreach (var duplicate in AddressReader.DuplicateRoutes([.. operations.Select(o => (o.Operation.Verb, o.Operation.Route, o.Operation.Version ?? version))]))
        {
            var first = operations[duplicate[0]].Operation;
            foreach (var index in duplicate.Skip(1))
            {
                var (other, location) = operations[index];
                host.Report(ApiDiagnostics.DuplicateRoute, location, first.Verb.ToString().ToUpperInvariant(), RouteText.Join(host.Group, first.Route), first.Name, other.Name);
            }
        }
    }

    public override HttpHost Host(HostContext host, HostModel shared, EquatableArray<HttpOperation> operations)
    {
        var (settings, compilation) = (host.Settings, host.Compilation);
        return new(shared, operations)
        {
            Kind = host.Kind,
            Group = host.Group,
            RoutePrefix = settings.Text("RoutePrefix") ?? "api",
            Version = settings.Text("Version"),
            VersionInQueryString = settings.Flag("VersionInQueryString") ?? false,
            DeclaresBaseType = host.Host.BaseType is { SpecialType: not SpecialType.System_Object },
            // One that can't be read is still the application's: the controller gets no other route beside it.
            DeclaredRoute = Routes(host) is [var route, ..] ? AddressReader.Template(route) ?? "" : null,
            DeclaresApiController = host.Host.GetAttributes().Any(a => a.AttributeClass.Is("Microsoft.AspNetCore.Mvc.ApiControllerAttribute")),
            // Asp.Versioning maps the versions: its Minimal API version sets, or for controllers its MVC application model, which applies the
            // attributes (Asp.Versioning.Http alone brings the attributes in, but MVC then ignores them).
            HasApiVersioning = compilation.GetTypeByMetadataName(host.Kind is HostKind.MinimalApi ? "Asp.Versioning.Builder.ApiVersionSet" : "Asp.Versioning.ApiVersioningApplicationModelProvider") is { },
            HasOpenApi = compilation.GetTypeByMetadataName(OpenApiEmit.TransformerContext) is { },
            // The version headers are written with Asp.Versioning.Http's policy managers and reporter, on either HTTP transport.
            WritesVersionHeaders = compilation.GetTypeByMetadataName("Asp.Versioning.IReportApiVersions") is { },
            AnswersThrownFailures = compilation.GetTypeByMetadataName(OpenApiEmit.ThrownFailures) is { },
        };
    }

    public override HostReading<HttpHost>[] Complete(HostReading<HttpHost>[] readings) => readings.ResolveCreatedLocations();

    private static AttributeData[] Routes(HostContext host) => host.Kind is HostKind.Controller ? AddressReader.DeclaredRoutes(host) : [];
}
