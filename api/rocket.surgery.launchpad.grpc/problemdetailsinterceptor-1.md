# ProblemDetailsInterceptor<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Grpc](/LaunchPad/api/rocket.surgery.launchpad.grpc.md)
- Version: `2.0.1-beta.511`
- Namespace: `Rocket.Surgery.LaunchPad.Grpc`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c372c41c31727c30f36b9036e9c3125f7bbf566b/src/Grpc/ProblemDetailsInterceptor.cs)
- Inherits: `Interceptor`

A shared interceptor for handling problem details exceptions

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Grpc;

public abstract class ProblemDetailsInterceptor<T>
    : Grpc.Core.Interceptors.Interceptor
    where T : Exception, IProblemDetailsData
{
    // ...
}
```

## Remarks

Create the interceptor with its status code

## Methods

- [AsyncUnaryCall(TRequest, ClientInterceptorContext<TRequest, TResponse>, AsyncUnaryCallContinuation<TRequest, TResponse>)](/LaunchPad/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1/methods.md#asyncunarycall-trequest-clientinterceptorcontext-trequest-tresponse-asyncunarycallcontinuation-trequest-tresponse) : `AsyncUnaryCall<TResponse>` -- Intercepts an asynchronous invocation of a simple remote call.
- [BlockingUnaryCall(TRequest, ClientInterceptorContext<TRequest, TResponse>, BlockingUnaryCallContinuation<TRequest, TResponse>)](/LaunchPad/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1/methods.md#blockingunarycall-trequest-clientinterceptorcontext-trequest-tresponse-blockingunarycallcontinuation-trequest-tresponse) : `TResponse` -- Intercepts a blocking invocation of a simple remote call.
- [ServerStreamingServerHandler(TRequest, IServerStreamWriter<TResponse>, ServerCallContext, ServerStreamingServerMethod<TRequest, TResponse>)](/LaunchPad/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1/methods.md#serverstreamingserverhandler-trequest-iserverstreamwriter-tresponse-servercallcontext-serverstreamingservermethod-trequest-tresponse) : `Task` -- Server-side handler for intercepting server streaming call.
- [UnaryServerHandler(TRequest, ServerCallContext, UnaryServerMethod<TRequest, TResponse>)](/LaunchPad/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1/methods.md#unaryserverhandler-trequest-servercallcontext-unaryservermethod-trequest-tresponse) : `Task<TResponse>` -- Server-side handler for intercepting an incoming unary call.
