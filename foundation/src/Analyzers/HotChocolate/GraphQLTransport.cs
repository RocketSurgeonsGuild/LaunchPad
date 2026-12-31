using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Rocket.Surgery.LaunchPad.Analyzers.HotChocolate;

/// <summary>What a GraphQL server needs of its operations: their field, and the names of their types.</summary>
internal sealed class GraphQLTransport : Transport<GraphQLHost, GraphQLOperation>
{
    public static GraphQLTransport Instance { get; } = new();

    public override bool Serves(HostKind kind) => kind is HostKind.GraphQLMutation;

    // Every mutation host extends the one Mutation type, wherever the application maps it.
    public override bool CanReadAddress(HostContext host) => true;

    // The name of the field, which [ApiOperation] decides first.
    public override bool CanReadAddress(OperationContext operation) => operation.OnRequest.Text("GraphQLName") is { } || AddressReader.CanRead(operation, [("Name", "GraphQLName")]);

    public override GraphQLOperation Operation(OperationRead read)
    {
        var operation = read.Operation;
        return new(read.Shared)
        {
            Field = Identifiers.CamelCase(operation.OnRequest.Text("GraphQLName") ?? operation.Settings.Text("Name") ?? operation.Name),
            // A GET is a query, anything else a mutation, unless [ApiOperation(GraphQLOperation)] says otherwise (Query = 1, Mutation = 2).
            IsQuery = operation.OnRequest.Number("GraphQLOperation") switch
            {
                1 => true,
                2 => false,
                _ => AddressReader.Verb(operation) == HttpVerb.Get,
            },
            InputTypeName = WireTypes.NestedName(read.WireType),
            ObjectTypeName = read.Response.NotNull is { } response && WireTypes.IsMessage(response) ? WireTypes.NestedName(response) : null,
        };
    }

    public override GraphQLHost Host(HostContext host, HostModel shared, EquatableArray<GraphQLOperation> operations) =>
        new(shared, operations) { DeclaresGraphQLType = host.Host.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ExtendObjectTypeAttribute)) };
}
