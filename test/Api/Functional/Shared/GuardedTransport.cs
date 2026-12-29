namespace Api.Functional;

/// <summary>The transport the guarded hosts answer over. It is here, and not in the server, because the tests reference that under an alias, which TUnit's generated code can't name.</summary>
public enum GuardedTransport
{
    MinimalApi,
    Controller,
    Grpc,
    ProtoFirstGrpc,
    GraphQL,
}
