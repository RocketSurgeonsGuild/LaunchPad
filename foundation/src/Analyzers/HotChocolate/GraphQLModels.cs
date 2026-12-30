
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Rocket.Surgery.LaunchPad.Analyzers.HotChocolate;

/// <summary>An operation as a GraphQL server serves it. It has no authentication schemes: HotChocolate authorizes a field against the user of its request.</summary>
internal sealed record GraphQLOperation : OperationModel
{
    public GraphQLOperation(OperationModel shared)
        : base(shared) { }

    /// <summary>The name of the field.</summary>
    public required string Field { get; init; }

    /// <summary>Whether the operation is a query, which a mutation host can't have.</summary>
    public required bool IsQuery { get; init; }

    /// <summary>The input type's name where the server gives it one: a nested one gets its container's in front. HotChocolate names any other itself.</summary>
    public required string? InputTypeName { get; init; }

    /// <summary>The same for the object type of the response.</summary>
    public required string? ObjectTypeName { get; init; }

    /// <summary>The reason a deprecated field gives: the <c>[Obsolete]</c> message, or the GraphQL default.</summary>
    public string DeprecationReason => DeprecationMessage is { Length: > 0 } message ? message : "No longer supported.";
}

/// <summary>A host whose operations are fields of the Mutation type.</summary>
internal sealed record GraphQLHost : HostModel<GraphQLOperation>
{
    public GraphQLHost(HostModel shared, EquatableArray<GraphQLOperation> operations)
        : base(shared, operations) { }

    /// <summary>Whether the class has its own <c>[ExtendObjectType]</c>.</summary>
    public required bool DeclaresGraphQLType { get; init; }
}
