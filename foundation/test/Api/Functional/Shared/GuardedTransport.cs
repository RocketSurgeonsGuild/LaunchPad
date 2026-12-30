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

/// <summary>What a host of the limited server says about its callers besides who they are.</summary>
public enum GuardedLimit
{
    /// <summary>A CORS policy and a rate limiting policy of its own.</summary>
    Policies,

    /// <summary>Neither CORS nor rate limiting, in an application that has both for every endpoint.</summary>
    None,

    /// <summary>An antiforgery token.</summary>
    Token,
}

/// <summary>Where the application adds a policy written in place, <c>RequireAuthorization(policy =&gt; ...)</c>, to the guarded hosts.</summary>
public enum GuardedPolicy
{
    None,

    /// <summary>On a group the hosts are mapped in.</summary>
    Group,

    /// <summary>On what mapping a host returns.</summary>
    Endpoint,
}
