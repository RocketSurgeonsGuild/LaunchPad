# ProblemDetailsInterceptor<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Grpc](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.grpc.md)
- Type: [ProblemDetailsInterceptor<T>](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1.md)
- Kind: `Methods`
- Members: `2`

A shared interceptor for handling problem details exceptions

<a id="serverstreamingserverhandler"></a>
<a id="serverstreamingserverhandler-trequest-iserverstreamwriter-tresponse-servercallcontext-serverstreamingservermethod-trequest-tresponse"></a>

## ServerStreamingServerHandler(TRequest, IServerStreamWriter<TResponse>, ServerCallContext, ServerStreamingServerMethod<TRequest, TResponse>)

- Name: `ServerStreamingServerHandler(TRequest, IServerStreamWriter<TResponse>, ServerCallContext, ServerStreamingServerMethod<TRequest, TResponse>)`
- Modifiers: `override`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/grpc/src/Grpc/ProblemDetailsInterceptor.cs#L63-L69)

Server-side handler for intercepting server streaming call.

```csharp
public abstract class ProblemDetailsInterceptor<T>
{
    public override Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request value of the incoming invocation.
- `responseStream` (`IServerStreamWriter<TResponse>`)
  The response stream of the incoming invocation.
- `context` (`ServerCallContext`)
  An instance of `Core.ServerCallContext` representing the context of the invocation.
- `continuation` (`ServerStreamingServerMethod<TRequest, TResponse>`)
  A delegate that asynchronously proceeds with the invocation, calling the next interceptor in the chain, or the service request handler, in case of the last interceptor and the interceptor can choose to call it zero or more times at its discretion. The interceptor has the ability to wrap or substitute the request value and the response stream when calling the continuation.

## Remarks

A stream has no response to answer with, so a stream request reports a failure by throwing, when its first item is asked for.

<a id="unaryserverhandler"></a>
<a id="unaryserverhandler-trequest-servercallcontext-unaryservermethod-trequest-tresponse"></a>

## UnaryServerHandler(TRequest, ServerCallContext, UnaryServerMethod<TRequest, TResponse>)

- Name: `UnaryServerHandler(TRequest, ServerCallContext, UnaryServerMethod<TRequest, TResponse>)`
- Modifiers: `override`
- Returns: `Task<TResponse>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/grpc/src/Grpc/ProblemDetailsInterceptor.cs#L42-L48)

Server-side handler for intercepting an incoming unary call.

```csharp
public abstract class ProblemDetailsInterceptor<T>
{
    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request value of the incoming invocation.
- `context` (`ServerCallContext`)
  An instance of `Core.ServerCallContext` representing the context of the invocation.
- `continuation` (`UnaryServerMethod<TRequest, TResponse>`)
  A delegate that asynchronously proceeds with the invocation, calling the next interceptor in the chain, or the service request handler, in case of the last interceptor and return the response value of the RPC. The interceptor can choose to call it zero or more times at its discretion.

## Returns

`Task<TResponse>` -- A future representing the response value of the RPC. The interceptor can simply return the return value from the continuation intact, or an arbitrary response value as it sees fit.
