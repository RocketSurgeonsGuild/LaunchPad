using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>How a request is made from what a call carries.</summary>
/// <param name="Members">The members of the type the transport carries, each with where its value comes from.</param>
/// <param name="SupportsWith">Whether a value can be changed with a <c>with</c> expression, where the members can't be assigned.</param>
internal sealed record RequestBinding(List<MemberModel> Members, bool SupportsWith);

/// <summary>
///     Reads how the members of a request are bound: from the route, the query string, a header, the body or the services. Only the HTTP servers
///     bind them one by one; gRPC and GraphQL carry the request as one value, whose members are still checked.
/// </summary>
internal static class BindingReader
{
    /// <summary>The binding of a request, or null, with a diagnostic, where a member can't be bound or the request can't be made.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="wireType">The type the transport carries.</param>
    /// <param name="members">Its members.</param>
    /// <param name="address">Where the operation is served over HTTP; null on another transport.</param>
    public static RequestBinding? Read(OperationContext operation, INamedTypeSymbol wireType, List<TypeMember> members, OperationAddress? address)
    {
        var failed = false;
        var hasBody = address?.HasBody ?? true;
        var tokens = address?.Tokens ?? [];
        var route = address?.Route ?? "";
        foreach (var token in tokens.Where(t => members.All(m => !string.Equals(m.Name, t, StringComparison.OrdinalIgnoreCase))))
        {
            operation.Report(ApiDiagnostics.RouteTokenWithoutMember, route, operation.Name, token, wireType.ToDisplayString());
            failed = true;
        }

        var bound = new List<MemberModel>();
        foreach (var member in members)
        {
            var attribute = AttributeNames(member);
            var token = RouteToken(tokens, member.Name);
            // [IfMatch] is the If-Match header, read as an entity tag: its text is bound as a string, then converted to the member's type.
            var isEntityTag = Has(attribute, KnownNames.IfMatchAttribute);
            var (entityTagType, entityTagCount) = isEntityTag ? EntityTagTypes.Of(member.Type) : (member.Type, EntityTagCount.One);
            var entityTag = isEntityTag ? EntityTagTypes.KindOf(entityTagType) : EntityTagKind.None;
            if (isEntityTag && entityTag == EntityTagKind.None)
            {
                operation.Report(ApiDiagnostics.EntityTagTypeNotSupported, wireType.Name, member.Name, "IfMatch", member.Type.ToDisplayString());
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
            if (address is { } && naming.FirstOrDefault(a => AttributeSettings.Of(a).IsUnreadable("Name")) is { } unreadable)
            {
                operation.Report(ApiDiagnostics.SettingNotReadable, operation.Name, $"the Name of [{AttributeSettings.NameOf(unreadable.AttributeClass!)}]", $"{wireType.Name}.{member.Name}", AttributeSettings.ValueNotReadable);
                failed = true;
            }

            var wireName = isEntityTag ? "If-Match" : isIdempotencyKey ? "Idempotency-Key" : WireName(naming) ?? ( source == BindingSource.Body ? Identifiers.JsonCamelCase(member.Name) : Identifiers.CamelCase(member.Name) );
            if (source == BindingSource.Route && token is null)
            {
                operation.Report(ApiDiagnostics.RouteMemberNotInRoute, wireType.Name, member.Name, route, Identifiers.CamelCase(member.Name));
                failed = true;
            }

            if (source == BindingSource.Route && token is { }) wireName = token;
            var (isSimple, isCollection) = isEntityTag ? (true, false) : Classify(member.Type, source == BindingSource.Query);
            if (source is BindingSource.Route or BindingSource.Query or BindingSource.Header && !isSimple)
            {
                var where = source == BindingSource.Route ? "route" : source == BindingSource.Header ? "headers" : "query string";
                var descriptor = IsComplex(member.Type) ? ApiDiagnostics.ComplexMemberNotBindable : ApiDiagnostics.MemberNotParsable;
                operation.Report(descriptor, wireType.Name, member.Name, member.Type.ToDisplayString(), where);
                failed = true;
            }

            // A reference type whose nullability is unknown (#nullable disable) may be null, so its entity tag is optional, not required.
            var isNullable = member.Type.NullableAnnotation == NullableAnnotation.Annotated
             || member.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
             || isEntityTag && member.Type.IsReferenceType && member.Type.NullableAnnotation == NullableAnnotation.None;
            // An entity tag's header is bound as text whatever the member's type, so the OpenAPI document describes it as a string. It is bound
            // as optional text even for a member that isn't nullable: the server answers 428, not the binder's 400, when it is missing.
            bound.Add(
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
                    source is BindingSource.Service or BindingSource.Ignored ? null : Documentation.Summary(member.Symbol, operation.Host.Documentation),
                    entityTag,
                    isEntityTag ? EntityTagTypes.Underlying(entityTagType).WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified() : null,
                    entityTagCount,
                    isCollection && HasNullableItems(member.Type),
                    member.Type.IsReferenceType && !isNullable
                )
            );
        }

        // Without a body the request is made here, so every member that is bound has to be one that can be set.
        if (!hasBody && bound.FirstOrDefault(m => m.ConstructorIndex < 0 && !m.CanAssign && !m.CanInit && m.Source != BindingSource.Ignored) is { } blocker)
        {
            operation.Report(ApiDiagnostics.RequestNotConstructible, wireType.ToDisplayString(), operation.Name, blocker.Name);
            failed = true;
        }

        var supportsWith = wireType.IsRecord || wireType.IsValueType;
        if (hasBody && !supportsWith)
        {
            foreach (var routeMember in bound.Where(m => m.Source is BindingSource.Route or BindingSource.Header or BindingSource.Service && !m.CanAssign))
            {
                operation.Report(ApiDiagnostics.RequestNotConstructible, wireType.ToDisplayString(), operation.Name, routeMember.Name);
                failed = true;
            }
        }

        return failed ? null : new(bound, supportsWith);
    }

    private static string?[] AttributeNames(TypeMember member) => [.. member.Attributes.Select(a => a.AttributeClass?.ToDisplayString())];

    private static string? RouteToken(string[] tokens, string name) => tokens.FirstOrDefault(t => string.Equals(t, name, StringComparison.OrdinalIgnoreCase));

    // The attributes that say which header or query string value a member is bound from. Another one with a Name, such as [Display], doesn't.
    private static AttributeData[] NamingAttributes(TypeMember member, BindingSource source)
    {
        string[] names = source is BindingSource.Header ? [KnownNames.ApiHeaderAttribute, "Microsoft.AspNetCore.Mvc.FromHeaderAttribute"]
            : source is BindingSource.Query ? [KnownNames.ApiQueryAttribute, "Microsoft.AspNetCore.Mvc.FromQueryAttribute"]
            : [];
        return [.. member.Attributes.Where(a => a.AttributeClass is { } attribute && names.Contains(attribute.MetadataName()))];
    }

    private static string? WireName(AttributeData[] naming) => naming.Select(a => AttributeSettings.Of(a).Text("Name")).FirstOrDefault(n => n is { });

    private static bool Has(string?[] attributes, params string[] names) => attributes.Any(a => a is { } && names.Any(n => a == n || a == n.Replace("`1", "")));

    /// <summary>The type a single route, query or header value parses to: the element of an array, the underlying type of a Nullable&lt;T&gt;.</summary>
    public static ITypeSymbol Element(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) type = array.ElementType;
        return type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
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
}
