# LaunchPadHttpClientBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [LaunchPadHttpClientBuilderExtensions](/LaunchPad/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Says what LaunchPad's resilience handler does for one client.

<a id="retryunsafemethods"></a>
<a id="retryunsafemethods-ihttpclientbuilder-bool"></a>

## RetryUnsafeMethods(IHttpClientBuilder, bool)

- Name: `RetryUnsafeMethods(IHttpClientBuilder, bool)`
- Modifiers: `extension`
- Returns: `IHttpClientBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/foundation/src/Foundation/LaunchPadHttpClientBuilderExtensions.cs#L20-L30)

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
