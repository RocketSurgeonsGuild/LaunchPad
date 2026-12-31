using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     What a request answers. For a union response the handler returns the union, and the transports carry its value case and answer each error
///     case in their own error shape: what the transports say of a response is about the value case.
/// </summary>
/// <param name="Kind">How the request is answered: a response that is <c>NoContent</c> is none.</param>
/// <param name="Returned">The type the handler returns.</param>
/// <param name="Value">The response the transports carry: the type itself, or a union's value case.</param>
/// <param name="Union">The union, where the handler returns one.</param>
/// <param name="ErrorCases">The union's error cases.</param>
internal sealed record ResponseTypes(MediatorRequestShape Kind, ITypeSymbol? Returned, ITypeSymbol? Value, UnionModel? Union, ITypeSymbol[] ErrorCases)
{
    /// <summary>Whether the value is a <c>Nullable&lt;T&gt;</c>.</summary>
    public bool IsNullableValueType => Value is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

    /// <summary>Whether the handler can answer null. A nullable union (<c>U?</c>) is answered as a nullable value case is.</summary>
    public bool IsNullable => Value is { } && ( Value.NullableAnnotation == NullableAnnotation.Annotated || IsNullableValueType || Union is { Nullable: true } );

    /// <summary>The value, or the <c>T</c> of a <c>Nullable&lt;T&gt;</c>.</summary>
    public ITypeSymbol? Underlying => Value is INamedTypeSymbol nullable && IsNullableValueType ? nullable.TypeArguments[0] : Value;

    /// <summary>The value's type where it isn't null.</summary>
    public ITypeSymbol? NotNull => IsNullableValueType ? Underlying : Value?.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

    /// <summary>The one value the handler answers, for a type with members: no stream, and no operation without an answer.</summary>
    public INamedTypeSymbol? Single => Kind == MediatorRequestShape.Unary ? NotNull as INamedTypeSymbol : null;
}

/// <summary>The operation a response points at, whose address the HTTP servers send as its Location.</summary>
/// <param name="Request">The request of that operation: the target of <c>[Creates]</c>, or of <c>[Starts&lt;T&gt;]</c>.</param>
/// <param name="StartsWork">Whether the response stands for work that finishes later.</param>
internal sealed record ResponseTarget(ITypeSymbol? Request, bool StartsWork);

/// <summary>The members of a response the HTTP servers send as headers.</summary>
/// <param name="ETag">The member with <c>[ETag]</c>.</param>
/// <param name="RetryAfter">The member with <c>[RetryAfter]</c>.</param>
internal sealed record ResponseHeaders(string? ETag, string? RetryAfter);

/// <summary>Reads what a request answers, and what the attributes of the response's type say of it. Each method answers null, with a diagnostic, for what is wrong.</summary>
internal static class ResponseReader
{
    /// <summary>The response's types.</summary>
    public static ResponseTypes? Read(OperationContext operation, MediatorRequestShape kind, ITypeSymbol? response)
    {
        var value = response;
        UnionModel? union = null;
        ITypeSymbol[] errorCases = [];
        // A stream of unions works per item: value cases are streamed, an error case ends the stream in the transport's error shape.
        if (kind is MediatorRequestShape.Unary or MediatorRequestShape.Stream && UnionResults.TryRead(response, out var unionType, out var cases, out var valueInterface))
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
                    operation.Report(ApiDiagnostics.UnionCaseWithoutStatus, errorCase.ToDisplayString(), unionType.ToDisplayString(), operation.Name, UnionResults.Words);
                    continue;
                }

                errors.Add(
                    new UnionCaseModel(
                        errorCase.Name,
                        errorCase.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified(),
                        caseStatus.Status,
                        caseStatus.Grpc,
                        caseStatus.GraphQL,
                        UnionResults.Members(errorCase, operation.Host.Documentation),
                        errorCase.ContainingType is { } outerCase ? outerCase.Name + errorCase.Name : null,
                        // A problem travels as the status, its detail and its case name, so it never needs a protobuf-net contract.
                        WireTypes.IsMessage(errorCase) && !UnionResults.IsProblemData(errorCase),
                        UnionResults.ProblemMembers(errorCase),
                        Documentation.Summary(errorCase, operation.Host.Documentation)
                    )
                );
            }

            if (errors.Count < errorCases.Length) return null;
            var unionNullable = response!.NullableAnnotation == NullableAnnotation.Annotated || response.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
            union = new UnionModel(unionType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualifiedNullable(), valueInterface, unionNullable, errors.ToEquatableArray());
            value = valueCase;
        }

        // A response, or a union's value case, is void when it's NoContent.
        if (value is { } && UnionResults.AnswersNothing(kind, value)) kind = MediatorRequestShape.Void;
        return new(kind, response, value, union, errorCases);
    }

    /// <summary>
    ///     <c>[Creates(typeof(GetRocket.Request))]</c> on the response: 201 Created, with a Location once the target's operation is found.
    ///     <c>[Starts&lt;GetLaunchStatus.Request&gt;]</c>: 202 Accepted, with a Location for the operation that reports the work's progress.
    /// </summary>
    public static ResponseTarget? Target(OperationContext operation, ResponseTypes response)
    {
        var creates = response.Underlying?.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.CreatesAttribute) || a.AttributeClass.Is(KnownNames.CreatesGenericAttribute));
        var starts = response.Underlying?.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.StartsAttribute) || a.AttributeClass.Is(KnownNames.StartsGenericAttribute));
        if (starts is null || creates is null) return new(AttributeTarget(starts ?? creates), starts is { });
        operation.Report(ApiDiagnostics.StartsAndCreates, response.Underlying!.ToDisplayString());
        return null;
    }

    /// <summary>The members the HTTP servers send as headers. A stream or a void answer has no single value, and so none.</summary>
    public static ResponseHeaders? Headers(OperationContext operation, ResponseTypes response)
    {
        if (response.Single is not { } type) return new(null, null);
        var members = TypeMember.Of(type);
        var tag = With(members, KnownNames.ETagAttribute);
        if (tag is { } && EntityTagTypes.KindOf(tag.Type) == EntityTagKind.None)
        {
            operation.Report(ApiDiagnostics.EntityTagTypeNotSupported, type.Name, tag.Name, "ETag", tag.Type.ToDisplayString());
            return null;
        }

        var retryAfter = With(members, KnownNames.RetryAfterAttribute);
        if (retryAfter is { } && !IsSeconds(retryAfter.Type))
        {
            operation.Report(ApiDiagnostics.RetryAfterNotSeconds, type.Name, retryAfter.Name, retryAfter.Type.ToDisplayString());
            return null;
        }

        return new(tag?.Name, retryAfter?.Name);
    }

    // The first public property of a response, its base types included, that carries an attribute.
    private static TypeMember? With(List<TypeMember> members, string attribute) => members.FirstOrDefault(m => m.Attributes.Any(a => a.AttributeClass.Is(attribute)));

    // A whole number of seconds the servers send as a long, or a TimeSpan, either of them nullable.
    private static bool IsSeconds(ITypeSymbol type)
    {
        var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return value.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_Byte or SpecialType.System_SByte
            || value.ToDisplayString() == "System.TimeSpan";
    }

    /// <summary>
    ///     <c>CursorPage&lt;T&gt;</c> or <c>OffsetPage&lt;T&gt;</c>, whose neighbours the HTTP servers link, and the query string name of the member of the
    ///     request that says which page to answer: the one that implements <c>ICursorPageRequest.After</c> or <c>IOffsetPageRequest.Page</c>, else the
    ///     member of that name; "after" or "page" when the request has neither.
    /// </summary>
    public static (PageKind Kind, string? Parameter) Paging(ResponseTypes response, INamedTypeSymbol request, List<MemberModel> members)
    {
        var paging = response.Kind == MediatorRequestShape.Unary ? Pages.KindOf(response.NotNull) : PageKind.None;
        if (paging == PageKind.None) return (paging, null);
        var (contract, name) = paging == PageKind.Cursor ? (KnownNames.CursorPageRequest, "After") : (KnownNames.OffsetPageRequest, "Page");
        var implemented = request.AllInterfaces.FirstOrDefault(i => i.Is(contract))?.GetMembers(name).FirstOrDefault() is { } declared
            ? request.FindImplementationForInterfaceMember(declared)?.Name
            : null;
        var member = members.FirstOrDefault(m => m.Source == BindingSource.Query && m.Name == implemented)
                  ?? members.FirstOrDefault(m => m.Source == BindingSource.Query && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
        return (paging, member?.WireName ?? Identifiers.CamelCase(name));
    }

    /// <summary>The documented public properties of a response type, by their camel-cased JSON names.</summary>
    public static EquatableArray<DescriptionModel> Descriptions(INamedTypeSymbol type, IReadOnlyDictionary<string, DocumentationEntry> documentation) =>
        TypeMember.Of(type)
           .Select(m => Documentation.Summary(m.Symbol, documentation) is { } summary ? new DescriptionModel(Identifiers.JsonCamelCase(m.Name), summary) : null)
           .OfType<DescriptionModel>()
           .ToEquatableArray();

    // The request type of [Creates]/[Starts]: the generic attribute's type argument, or the Type the other one is given.
    private static ITypeSymbol? AttributeTarget(AttributeData? attribute) =>
        attribute?.AttributeClass is { IsGenericType: true } generic ? generic.TypeArguments[0] : attribute?.ConstructorArguments.FirstOrDefault().Value as ITypeSymbol;
}
