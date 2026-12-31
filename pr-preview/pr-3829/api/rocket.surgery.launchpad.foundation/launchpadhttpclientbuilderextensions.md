# LaunchPadHttpClientBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/foundation/src/Foundation/LaunchPadHttpClientBuilderExtensions.cs)

Says what LaunchPad's resilience handler does for one client.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class LaunchPadHttpClientBuilderExtensions
{
    // ...
}
```

## Methods

- [RetryUnsafeMethods(IHttpClientBuilder, bool)](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions/methods.md#retryunsafemethods-ihttpclientbuilder-bool) : `IHttpClientBuilder` `extension` -- Has this client retry a request whatever its method, POST included, or not. Use it where the server handles a repeated request once, for example by an idempotency key.
