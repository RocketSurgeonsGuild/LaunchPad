# ProblemDetailsInterceptor<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Grpc](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.grpc.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Grpc`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/grpc/src/Grpc/ProblemDetailsInterceptor.cs)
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

- [ServerStreamingServerHandler(TRequest, IServerStreamWriter<TResponse>, ServerCallContext, ServerStreamingServerMethod<TRequest, TResponse>)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1/methods.md#serverstreamingserverhandler-trequest-iserverstreamwriter-tresponse-servercallcontext-serverstreamingservermethod-trequest-tresponse) : `Task` -- Server-side handler for intercepting server streaming call.
- [UnaryServerHandler(TRequest, ServerCallContext, UnaryServerMethod<TRequest, TResponse>)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.grpc/problemdetailsinterceptor-1/methods.md#unaryserverhandler-trequest-servercallcontext-unaryservermethod-trequest-tresponse) : `Task<TResponse>` -- Server-side handler for intercepting an incoming unary call.
