namespace Generators.TestSupport;

/// <summary>The kinds of operation host, one per transport.</summary>
public enum HostCase
{
    MinimalApi,
    Controller,
    GrpcService,
    GraphQLMutation,
}
