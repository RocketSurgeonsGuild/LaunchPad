using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Mediator;

/// <summary>One member of an error case, carried in the transport's error shape.</summary>
/// <param name="Name">The C# property name.</param>
/// <param name="WireName">The camel-cased name on the wire (a ProblemDetails extension, a GraphQL error extension).</param>
/// <param name="Type">The member's type for <c>typeof</c>, fully qualified, which the generated OpenAPI transformers describe; null for problem data.</param>
/// <param name="Summary">The member's XML documentation summary, the description of its schema.</param>
/// <param name="IsFailures">It holds the failures of a request by path, whatever kind of dictionary it is.</param>
internal sealed record UnionMemberModel(string Name, string WireName, string? Type = null, string? Summary = null, bool IsFailures = false);

/// <summary>An error case of a union response and what each transport answers for it.</summary>
/// <param name="Name">The case name the wire carries: the case type's simple name (<c>NotFound</c>).</param>
/// <param name="Type">The case type, fully qualified.</param>
/// <param name="StatusCode">The HTTP status.</param>
/// <param name="GrpcStatus">The <c>Grpc.Core.StatusCode</c> member name.</param>
/// <param name="GraphQLCode">The GraphQL error category (<c>NOT_FOUND</c>), carried next to the case name.</param>
/// <param name="NestedName">For a nested case type, its name with its container's in front (<c>GetRocketNotFound</c>), as protobuf-net names it.</param>
/// <param name="IsMessage">The case is a class protobuf-net can serialize as it is (the gRPC <c>case-bin</c> trailer).</param>
/// <param name="Summary">The case type's XML documentation summary, the description of its OpenAPI schema.</param>
/// <param name="ProblemMembers">
///     For a case implementing <c>Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData</c>, its problem data: the property and the reserved
///     key the generated helpers map it to (<c>$detail</c>, <c>$title</c>, <c>$type</c>, <c>$instance</c>, <c>$properties</c>).
/// </param>
internal sealed record UnionCaseModel(
    string Name,
    string Type,
    int StatusCode,
    string GrpcStatus,
    string GraphQLCode,
    EquatableArray<UnionMemberModel> Members,
    string? NestedName,
    bool IsMessage,
    EquatableArray<UnionMemberModel> ProblemMembers,
    string? Summary = null
)
{
    /// <summary>The case's <c>Detail</c>, which the gRPC status and the GraphQL error use as their message.</summary>
    public string? DetailMember => ProblemMembers.FirstOrDefault(m => m.WireName == "$detail")?.Name;

    /// <summary>The property with the failures of a request, as <c>Invalid</c> and <c>UnprocessableEntity</c> have: gRPC sends them in a trailer of their own.</summary>
    public string? FailuresMember => Members.FirstOrDefault(m => m.IsFailures)?.Name;
}

/// <summary>
///     A response that is a union of its value case and its error cases. The operation's response type is the value case; the handler
///     returns <see cref="Type" />, and the server answers each error case in its transport's error shape.
/// </summary>
/// <param name="Type">The union type the handler returns, fully qualified.</param>
/// <param name="ValueInterface">
///     The <c>IUnion</c> the server reads <c>Value</c> through, when the union doesn't expose it publicly (an explicit implementation).
/// </param>
/// <param name="Nullable">The handler returns <c>U?</c>: a null union answers like a null value case.</param>
internal sealed record UnionModel(string Type, string? ValueInterface, bool Nullable, EquatableArray<UnionCaseModel> Errors);

/// <summary>
///     Union responses: how the generators recognise a union type and what each of its error cases answers.
/// </summary>
/// <remarks>
///     <para>
///         This is the one place that knows what a union looks like (docs/design/union-types.md). It follows C# 15: a type marked with
///         <c>System.Runtime.CompilerServices.UnionAttribute</c> or implementing <c>IUnion</c> (matched by full name, as a hand-written union may
///         declare its own copies), whose case types are the parameter types of its public one-parameter constructors, in declaration order,
///         and whose current case is its <c>object? Value</c>. A native <c>union</c> declaration lowers to exactly that, and so does a
///         hand-written custom union.
///     </para>
///     <para>
///         An error case is known by <c>[ApiError]</c> on its type or by its name; the value case is the first case that is neither, and any
///         other case that is neither is LPAD1028. A union whose cases are all error cases takes its first case as the value.
///     </para>
///     <para>
///         A union of one case is no choice: as a response it is a plain type (<see cref="TryRead" />), so the servers write it and the JSON
///         context manifest lists it as it is. System.Text.Json writes the case of such a union too, which <see cref="Cases" /> has.
///     </para>
/// </remarks>
internal static class UnionResults
{
    public const string Failures = "global::System.Collections.Generic.IReadOnlyDictionary<string, global::Rocket.Surgery.LaunchPad.Foundation.ValidationError[]>";
    private const string UnionAttribute = "System.Runtime.CompilerServices.UnionAttribute";
    private const string UnionInterface = "System.Runtime.CompilerServices.IUnion";
    private const string ProblemDetailsData = "Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData";
    public const string Problem = "Rocket.Surgery.LaunchPad.Foundation.Problem";

    /// <summary>The standard problem cases a <c>Problem</c> case stands for, tested before <c>Problem</c> itself (docs/design/union-types.md 3.5).</summary>
    private static readonly string[] StandardProblems = ["NotFound", "Invalid", "UnprocessableEntity", "Unauthorized", "Forbidden", "Conflict", "PreconditionFailed"];

    /// <summary>The problem data of an <c>IProblemDetailsData</c> case, by property name, and the reserved keys the helpers map them to.</summary>
    private static readonly (string Property, string Key)[] ProblemData =
        [("Detail", "$detail"), ("Title", "$title"), ("Link", "$type"), ("Instance", "$instance"), ("Properties", "$properties")];

    /// <summary>
    ///     A case name's statuses, matched in this order: the first rule whose word the name starts or ends with wins. The table is the one
    ///     #3147 lists for LaunchPad's standard error cases (<c>Rocket.Surgery.LaunchPad.Foundation.NotFound</c>, <c>Invalid</c>, …), whose
    ///     names it matches.
    /// </summary>
    private static readonly (string Word, int Status, string Grpc, string GraphQL)[] Rules =
    [
        ("NotFound", 404, "NotFound", "NOT_FOUND"),
        ("Unauthorized", 401, "Unauthenticated", "UNAUTHENTICATED"),
        ("Unauthenticated", 401, "Unauthenticated", "UNAUTHENTICATED"),
        ("Forbidden", 403, "PermissionDenied", "FORBIDDEN"),
        ("Conflict", 409, "FailedPrecondition", "CONFLICT"),
        // A stale If-Match: Aborted is gRPC's status for a failed test-and-set, where the caller reads again and retries.
        ("PreconditionFailed", 412, "Aborted", "PRECONDITION_FAILED"),
        // Validation failures answer 422 (decided 2026-11-09); a request that is malformed or can never succeed is Invalid, 400.
        ("UnprocessableEntity", 422, "InvalidArgument", "BAD_USER_INPUT"),
        ("Validation", 422, "InvalidArgument", "BAD_USER_INPUT"),
        ("Invalid", 400, "InvalidArgument", "BAD_USER_INPUT"),
    ];

    /// <summary>Endings ignored when a case name is matched: <c>RocketNotFoundError</c> is a not-found case.</summary>
    private static readonly string[] Endings = ["Error", "Exception", "Problem", "Failure", "Result"];

    /// <summary>A response or a case that means "no value": Foundation's <c>NoContent</c>. One that may be null (<c>NoContent?</c>) is a value.</summary>
    public static bool IsUnit(ITypeSymbol type) => type.Is(KeryxMediator.UnitType);

    /// <summary>Whether a response, or the value case of a union, answers with nothing. An item of a stream is always written, whatever it is.</summary>
    public static bool AnswersNothing(MediatorRequestShape kind, ITypeSymbol value) => kind is not MediatorRequestShape.Stream && IsUnit(value);

    /// <summary>The words a case name can match, for the diagnostic.</summary>
    public static string Words => "NotFound, Invalid, Validation, UnprocessableEntity, Unauthorized, Forbidden, Conflict or PreconditionFailed";

    /// <summary>
    ///     The case types of a union in declaration order, however many there are, or null when the type isn't a union. That of a
    ///     <c>Nullable&lt;U&gt;</c> is <c>U</c>.
    /// </summary>
    public static IReadOnlyList<ITypeSymbol>? Cases(ITypeSymbol? type) => Find(type) is { } union ? Cases(union) : null;

    /// <summary>
    ///     Reads <paramref name="type" /> as a union response: its case types in declaration order, and the <c>IUnion</c> to read <c>Value</c>
    ///     through when the union doesn't expose it publicly. False when it isn't a union or has fewer than two cases.
    /// </summary>
    public static bool TryRead(ITypeSymbol? type, out INamedTypeSymbol union, out IReadOnlyList<ITypeSymbol> cases, out string? valueInterface)
    {
        union = Find(type)!;
        cases = union is null ? [] : Cases(union);
        valueInterface = null;
        if (cases.Count < 2) return false;

        var publicValue = union!.GetMembers("Value").OfType<IPropertySymbol>().Any(p => p is { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } });
        valueInterface = publicValue ? null : union.AllInterfaces.FirstOrDefault(i => i.Is(UnionInterface))?.FullyQualified();
        return true;
    }

    // The attribute or IUnion, by full name (docs/design/union-types.md, section 4, rule 1). Both are needed: Roslyn doesn't surface [Union]
    // through GetAttributes() on a native `union` declaration or on a union read from metadata, and a hand-written union may carry the attribute
    // without implementing IUnion.
    private static INamedTypeSymbol? Find(ITypeSymbol? type)
    {
        if (type is not INamedTypeSymbol named) return null;
        // Nullable<U> of a struct union: the union is U.
        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && named.TypeArguments[0] is INamedTypeSymbol inner) named = inner;
        return named.GetAttributes().Any(a => a.AttributeClass.Is(UnionAttribute)) || named.AllInterfaces.Any(i => i.Is(UnionInterface)) ? named : null;
    }

    // Not IsImplicitlyDeclared: the case constructors of a native `union` declaration are, while it is in source.
    private static ITypeSymbol[] Cases(INamedTypeSymbol union) =>
    [
        .. union.InstanceConstructors
                .Where(c => c is { DeclaredAccessibility: Accessibility.Public, Parameters: [{ RefKind: RefKind.None or RefKind.In }] })
                .Select(c => c.Parameters[0].Type),
    ];

    /// <summary>
    ///     The value case of a union: the first case that isn't an error case (#3147's contract: an error case is known by its type, its name or
    ///     <c>[ApiError]</c>), or the first of all where each looks like one, as a <c>ForbiddenZone</c> does.
    /// </summary>
    public static ITypeSymbol ValueCase(IReadOnlyList<ITypeSymbol> cases) => cases.FirstOrDefault(c => Status(c) is null) ?? cases[0];

    /// <summary>
    ///     An error case's statuses: from <c>[ApiError]</c> on its type, else from its name. Null when neither says, which is LPAD1028.
    /// </summary>
    public static (int Status, string Grpc, string GraphQL)? Status(ITypeSymbol errorCase)
    {
        var attribute = errorCase.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.ApiErrorAttribute));
        // Problem itself, after the standard cases it expands to (Expand): a problem of a kind the server doesn't know.
        if (attribute is null && errorCase.Is(Problem)) return (500, "Internal", "INTERNAL_SERVER_ERROR");
        var byName = FromName(errorCase.Name);
        if (attribute is null) return byName;

        var status = attribute.ConstructorArguments.FirstOrDefault().Value as int? ?? byName?.Status ?? 500;
        var named = AttributeSettings.Of(attribute);
        var grpc = named.TryGetValue("GrpcStatus", out var g) && g.Value is int grpcStatus && GrpcStatusNames.TryGetValue(grpcStatus, out var grpcName)
            ? grpcName
            : byName is { } n && n.Status == status ? n.Grpc : GrpcFromHttp(status);
        var graphQL = named.TryGetValue("GraphQLCode", out var c) && c.Value is string { Length: > 0 } code
            ? code
            : byName is { } m && m.Status == status ? m.GraphQL : GraphQLFromHttp(status);
        return (status, grpc, graphQL);
    }

    /// <summary>The statuses a case name implies, or null when it matches no rule.</summary>
    public static (int Status, string Grpc, string GraphQL)? FromName(string name)
    {
        foreach (var ending in Endings)
        {
            if (name.Length > ending.Length && name.EndsWith(ending, StringComparison.Ordinal))
            {
                name = name[..^ending.Length];
                break;
            }
        }

        foreach (var (word, status, grpc, graphQL) in Rules)
        {
            if (name.StartsWith(word, StringComparison.Ordinal) || name.EndsWith(word, StringComparison.Ordinal)) return (status, grpc, graphQL);
        }

        return null;
    }

    /// <summary>Whether an error case carries problem data: it implements <c>Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData</c>.</summary>
    public static bool IsProblemData(ITypeSymbol errorCase) => errorCase.AllInterfaces.Any(i => i.Is(ProblemDetailsData));

    /// <summary>
    ///     Whether an error case is written as problem details and nothing else, by every transport: LaunchPad's standard problems. The value case
    ///     of a union is written as it is, whatever it implements.
    /// </summary>
    public static bool IsProblem(ITypeSymbol errorCase) => errorCase.Is(Problem) || IsProblemData(errorCase);

    /// <summary>
    ///     The cases an error case stands for: <c>Problem</c> is each standard problem case its assembly declares, then itself, so the server tells
    ///     them apart at runtime; any other case is itself.
    /// </summary>
    public static IEnumerable<ITypeSymbol> Expand(ITypeSymbol errorCase) =>
        errorCase.Is(Problem)
            ? StandardProblems
             .Select(name => errorCase.ContainingAssembly.GetTypeByMetadataName($"Rocket.Surgery.LaunchPad.Foundation.{name}"))
             .OfType<ITypeSymbol>()
             .Append(errorCase)
            : [errorCase];

    /// <summary>The problem data an <c>IProblemDetailsData</c> case has, mapped to the helpers' reserved keys; empty for any other case.</summary>
    public static EquatableArray<UnionMemberModel> ProblemMembers(ITypeSymbol errorCase) =>
        IsProblemData(errorCase)
            ? ProblemData.Where(data => HasProperty(errorCase, data.Property)).Select(data => new UnionMemberModel(data.Property, data.Key)).ToEquatableArray()
            : EquatableArray<UnionMemberModel>.Empty;

    private static bool HasProperty(ITypeSymbol type, string name)
    {
        for (var current = type; current is { }; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is IPropertySymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } })
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    ///     The camel-cased public, readable instance properties of an error case, carried as its members on the wire. A case with problem data
    ///     carries that separately (<see cref="ProblemMembers" />).
    /// </summary>
    public static EquatableArray<UnionMemberModel> Members(ITypeSymbol errorCase, IReadOnlyDictionary<string, DocumentationEntry>? documentation = null)
    {
        var members = new List<UnionMemberModel>();
        var problemData = IsProblemData(errorCase);
        for (var current = errorCase; current is { SpecialType: not SpecialType.System_Object and not SpecialType.System_ValueType }; current = current.BaseType)
        {
            if (current.SpecialType != SpecialType.None) break;
            members.AddRange(NewMembers(current, members, problemData, documentation));
        }

        return members.ToEquatableArray();
    }

    // The members a type declares that a derived type didn't already contribute; outside Members' loop, so the loop body runs no LINQ.
    private static IEnumerable<UnionMemberModel> NewMembers(ITypeSymbol type, List<UnionMemberModel> members, bool problemData, IReadOnlyDictionary<string, DocumentationEntry>? documentation) =>
        type.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(p => p is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod: { } } && p.Name != "EqualityContract")
            .Where(p => members.All(m => m.Name != p.Name))
            .Where(p => !problemData || ProblemData.All(data => data.Property != p.Name))
            .Select(
                 p => new UnionMemberModel(
                     p.Name,
                     Identifiers.CamelCase(p.Name),
                     p.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(),
                     documentation is null ? null : Documentation.Summary(p, documentation),
                     p.Type.AllInterfaces.Any(static z => z.FullyQualified() == Failures) || p.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified() == Failures
                 )
             )
            .ToArray();

    // The gRPC status for an HTTP status an [ApiError] names without one: the mapping gRPC's own HTTP/2 gateway uses.
    private static string GrpcFromHttp(int status) => status switch
    {
        400 or 422 => "InvalidArgument",
        401 => "Unauthenticated",
        403 => "PermissionDenied",
        404 or 410 => "NotFound",
        409 => "FailedPrecondition",
        412 => "Aborted",
        429 => "ResourceExhausted",
        499 => "Cancelled",
        501 => "Unimplemented",
        503 => "Unavailable",
        504 => "DeadlineExceeded",
        >= 400 and < 500 => "FailedPrecondition",
        _ => "Internal",
    };

    private static string GraphQLFromHttp(int status) => status switch
    {
        400 or 422 => "BAD_USER_INPUT",
        401 => "UNAUTHENTICATED",
        403 => "FORBIDDEN",
        404 or 410 => "NOT_FOUND",
        409 => "CONFLICT",
        412 => "PRECONDITION_FAILED",
        >= 400 and < 500 => "BAD_REQUEST",
        _ => "INTERNAL_SERVER_ERROR",
    };

    // Grpc.Core.StatusCode by value, so [ApiError(GrpcStatus = 5)] needs no gRPC reference in the contracts project.
    private static readonly Dictionary<int, string> GrpcStatusNames = new()
    {
        [0] = "OK",
        [1] = "Cancelled",
        [2] = "Unknown",
        [3] = "InvalidArgument",
        [4] = "DeadlineExceeded",
        [5] = "NotFound",
        [6] = "AlreadyExists",
        [7] = "PermissionDenied",
        [8] = "ResourceExhausted",
        [9] = "FailedPrecondition",
        [10] = "Aborted",
        [11] = "OutOfRange",
        [12] = "Unimplemented",
        [13] = "Internal",
        [14] = "Unavailable",
        [15] = "DataLoss",
        [16] = "Unauthenticated",
    };
}
