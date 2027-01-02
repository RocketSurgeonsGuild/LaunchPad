# LaunchPadHttpClientBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Type: [LaunchPadHttpClientBuilderExtensions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Says what LaunchPad's resilience handler does for one client.

<a id="retryunsafemethods"></a>
<a id="retryunsafemethods-ihttpclientbuilder-bool"></a>

## RetryUnsafeMethods(IHttpClientBuilder, bool)

- Name: `RetryUnsafeMethods(IHttpClientBuilder, bool)`
- Modifiers: `extension`
- Returns: `IHttpClientBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/LaunchPadHttpClientBuilderExtensions.cs#L20-L30)

Has this client retry a request whatever its method, POST included, or not. Use it where the server handles a repeated request once, for example by an idempotency key.

```csharp
public static class LaunchPadHttpClientBuilderExtensions
{
    public static IHttpClientBuilder RetryUnsafeMethods(
        this IHttpClientBuilder builder,
        bool retry = true)
    {
        // ...
    }
}
```

## Parameters

- `builder` (`IHttpClientBuilder`)
  The client. In `ConfigureHttpClientDefaults` it is every client.
- `retry` (`bool`) `optional`
  Whether it does.

## Returns

`IHttpClientBuilder` -- The client.
