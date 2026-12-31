# LaunchPadHttpClientBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1882`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.325e27f9f669c94988a8755b4d0522b8c9a7c592/foundation/src/Foundation/LaunchPadHttpClientBuilderExtensions.cs)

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

- [RetryUnsafeMethods(IHttpClientBuilder, bool)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions/methods.md#retryunsafemethods-ihttpclientbuilder-bool) : `IHttpClientBuilder` `extension` -- Has this client retry a request whatever its method, POST included, or not. Use it where the server handles a repeated request once, for example by an idempotency key.
