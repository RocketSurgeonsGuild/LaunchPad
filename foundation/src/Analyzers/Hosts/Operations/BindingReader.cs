using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>How a request is made from what a call carries.</summary>
/// <param name="Members">The members of the type the transport carries, each with where its value comes from.</param>
/// <param name="SupportsWith">Whether a value can be changed with a <c>with</c> expression, where the members can't be assigned.</param>
internal sealed record RequestBinding(List<MemberModel> Members, bool SupportsWith);

/// <summary>
///     Reads how the members of a request are bound: from the route, the query string, a header, the body or the services. Only the HTTP servers
///     bind them one by one; gRPC and GraphQL carry the request as one value, where the attributes that name one of these have no effect.
/// </summary>
/// <remarks>
///     Where a value comes from is <see cref="MemberOrigin" />, what it is called <see cref="WireName" />, and how its text is read
///     <see cref="TextValues" />. What can't be bound is reported here.
/// </remarks>
internal static class BindingReader
{
    /// <summary>The binding of a request, or null, with a diagnostic, where a member can't be bound or the request can't be made.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="wireType">The type the transport carries.</param>
    /// <param name="members">Its members.</param>
    /// <param name="address">Where the operation is served over HTTP; null on another transport.</param>
    public static RequestBinding? Read(OperationContext operation, INamedTypeSymbol wireType, List<TypeMember> members, OperationAddress? address)
    {
        var hasBody = address?.HasBody ?? true;
        var supportsWith = wireType.IsRecord || wireType.IsValueType;
        var succeeded = HasMemberForEachToken(operation, wireType, members, address);
        var setsRequired = FillingReader.SetsRequiredMembers(TypeMember.ConstructorOf(wireType, [.. members.Select(static m => m.Symbol)]));
        var bound = new List<MemberModel>();
        foreach (var member in members)
        {
            var origin = address is null ? MemberOrigin.InOneValue(member) : MemberOrigin.Of(member, address.Tokens, hasBody);
            var (entityTagType, entityTagCount) = origin.IsEntityTag ? EntityTagTypes.Of(member.Type) : (member.Type, EntityTagCount.One);
            var entityTag = origin.IsEntityTag ? EntityTagTypes.KindOf(entityTagType) : EntityTagKind.None;
            if (origin.IsEntityTag && entityTag == EntityTagKind.None)
            {
                operation.Report(ApiDiagnostics.EntityTagTypeNotSupported, wireType.Name, member.Name, "IfMatch", member.Type.ToDisplayString());
                succeeded = false;
                continue;
            }

            var name = WireName.Of(member, origin);
            var keyType = origin is { IsIdempotencyKey: true, Source: BindingSource.Header } ? IdempotencyKeyMember.KeyType(member.Type) : null;
            var (isReadable, isCollection) = origin.IsEntityTag || keyType is { } ? (true, false) : TextValues.Read(member.Type, origin.Source == BindingSource.Query);
            if (!CanBind(operation, wireType, member, address, origin, name, isReadable)) succeeded = false;
            var model = Model(operation, member, origin, name.Name, isCollection) with { IsRequired = member.Symbol.IsRequired && !setsRequired };
            bound.Add(origin.IsEntityTag ? AsEntityTag(model, member, entityTag, entityTagType, entityTagCount) : keyType is { } ? AsIdempotencyKey(model, keyType) : model);
        }

        return CanMake(operation, wireType, bound, hasBody, supportsWith) && succeeded ? new(bound, supportsWith) : null;
    }

    private static bool HasMemberForEachToken(OperationContext operation, INamedTypeSymbol wireType, List<TypeMember> members, OperationAddress? address)
    {
        if (address is null) return true;
        string[] missing = [.. address.Tokens.Where(t => members.All(m => !string.Equals(m.Name, t, StringComparison.OrdinalIgnoreCase)))];
        foreach (var token in missing)
        {
            operation.Report(ApiDiagnostics.RouteTokenWithoutMember, address.Route, operation.Name, token, wireType.ToDisplayString());
        }

        return missing.Length == 0;
    }

    private static bool CanBind(
        OperationContext operation,
        INamedTypeSymbol wireType,
        TypeMember member,
        OperationAddress? address,
        MemberOrigin origin,
        WireName name,
        bool isReadable
    )
    {
        var canBind = true;
        // Bound from a header of another name, a value that only a gateway sets would be the caller's to say.
        if (name.Unreadable is { } unreadable)
        {
            operation.Report(ApiDiagnostics.SettingNotReadable, operation.Name, $"the Name of [{AttributeSettings.NameOf(unreadable.AttributeClass!)}]", $"{wireType.Name}.{member.Name}", AttributeSettings.ValueNotReadable);
            canBind = false;
        }

        if (origin is { Source: BindingSource.Route, Token: null })
        {
            operation.Report(ApiDiagnostics.RouteMemberNotInRoute, wireType.Name, member.Name, address?.Route ?? "", Identifiers.CamelCase(member.Name));
            canBind = false;
        }

        if (origin.IsText && !isReadable)
        {
            var where = origin.Source == BindingSource.Route ? "route" : origin.Source == BindingSource.Header ? "headers" : "query string";
            var descriptor = TextValues.IsComplex(member.Type) ? ApiDiagnostics.ComplexMemberNotBindable : ApiDiagnostics.MemberNotParsable;
            operation.Report(descriptor, wireType.Name, member.Name, member.Type.ToDisplayString(), where);
            canBind = false;
        }

        return canBind;
    }

    private static MemberModel Model(OperationContext operation, TypeMember member, MemberOrigin origin, string name, bool isCollection)
    {
        var isNullable = member.Type.NullableAnnotation == NullableAnnotation.Annotated || member.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        var element = origin.IsText ? TextValues.Element(member.Type) : null;
        return new(
            member.Name,
            name,
            member.Type.FullyQualifiedNullable(),
            member.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualifiedNullable(),
            origin.Source,
            isNullable,
            isCollection,
            member.CanAssign,
            member.CanInit,
            member.ConstructorIndex,
            element is null ? ParseKind.None : TextValues.ParseKindOf(element),
            element is null ? null : NotNull(element),
            origin.IsSent ? SchemaRules.Read(member.Attributes) : EquatableArray<SchemaRuleModel>.Empty,
            origin.IsSent ? Documentation.Summary(member.Symbol, operation.Host.Documentation) : null,
            HasNullableItems: isCollection && TextValues.HasNullableItems(member.Type),
            DefaultIsNull: member.Type.IsReferenceType && !isNullable,
            ParameterDefault: member.Parameter is { } parameter ? ParameterDefault.Of(parameter) : null
        );
    }

    // The key's header is bound as optional text, so the OpenAPI document describes it as a string and no text is refused before the idempotency
    // behavior answers for it.
    private static MemberModel AsIdempotencyKey(MemberModel model, ITypeSymbol keyType) => model with
    {
        Type = "string?",
        TypeWithoutNullable = "string",
        IsNullable = true,
        ParseKind = ParseKind.String,
        ParseType = "string",
        KeyType = NotNull(keyType),
        DefaultIsNull = false,
    };

    // An entity tag's header is bound as text whatever the member's type, so the OpenAPI document describes it as a string. It is bound as
    // optional text even for a member that isn't nullable: the server answers 428, not the binder's 400, when it is missing.
    private static MemberModel AsEntityTag(MemberModel model, TypeMember member, EntityTagKind kind, ITypeSymbol entityTagType, EntityTagCount count)
    {
        // A reference type whose nullability is unknown (#nullable disable) may be null, so its entity tag is optional, not required.
        var isNullable = model.IsNullable || ( member.Type.IsReferenceType && member.Type.NullableAnnotation == NullableAnnotation.None );
        return model with
        {
            Type = "string?",
            TypeWithoutNullable = "string",
            IsNullable = isNullable,
            ParseKind = ParseKind.String,
            ParseType = "string",
            EntityTag = kind,
            EntityTagType = NotNull(EntityTagTypes.Underlying(entityTagType)),
            EntityTagCount = count,
            DefaultIsNull = member.Type.IsReferenceType && !isNullable,
        };
    }

    private static string NotNull(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).FullyQualified();

    // Without a body the request is made by the server, so every member that is bound has to be one that can be set. With one it is changed
    // after it was read, by an assignment or a `with` expression. What the server fills then is the FillingReader's.
    private static bool CanMake(OperationContext operation, INamedTypeSymbol wireType, List<MemberModel> bound, bool hasBody, bool supportsWith)
    {
        MemberModel[] blockers = [
            .. hasBody
                ? bound.Where(m => !supportsWith && m.Source is BindingSource.Route or BindingSource.Header && !m.CanAssign)
                : bound.Where(static m => m is { ConstructorIndex: < 0, CanAssign: false, CanInit: false } && m.Source != BindingSource.Ignored).Take(1),
        ];
        foreach (var blocker in blockers)
        {
            operation.Report(ApiDiagnostics.RequestNotConstructible, wireType.ToDisplayString(), operation.Name, blocker.Name);
        }

        return blockers.Length == 0;
    }
}
