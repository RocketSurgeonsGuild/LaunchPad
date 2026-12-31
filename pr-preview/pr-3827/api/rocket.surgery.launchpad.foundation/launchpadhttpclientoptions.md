# LaunchPadHttpClientOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1896`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/Foundation/LaunchPadHttpClientOptions.cs)

What the resilience handler LaunchPad adds to every `Http.HttpClient` of the client factory retries ( [StandardResilienceJoint](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/standardresiliencejoint.md)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class LaunchPadHttpClientOptions
{
    // ...
}
```

## Remarks

It retries GET, HEAD, OPTIONS, TRACE and QUERY, which are safe to send twice. A request with any other method is sent once: one that timed out may have been handled. The handler's timeouts, rate limiter and circuit breaker are the same for every method.

## Constructors

- [LaunchPadHttpClientOptions](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions/constructors.md#constructor)

## Properties

- [Clients](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions/properties.md#clients) : `IDictionary<string, bool>` `get` -- The clients that don't do as [LaunchPadHttpClientOptions.RetryUnsafeMethods](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions/properties.md#retryunsafemethods) says, by name: whether each retries a request whatever its method. [LaunchPadHttpClientBuilderExtensions.RetryUnsafeMethods(IHttpClientBuilder, bool)](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions/methods.md#retryunsafemethods-ihttpclientbuilder-bool) adds a client.
- [RetryUnsafeMethods](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions/properties.md#retryunsafemethods) : `bool` `get; set` -- Whether every client retries a request whatever its method. The default is `false`.
