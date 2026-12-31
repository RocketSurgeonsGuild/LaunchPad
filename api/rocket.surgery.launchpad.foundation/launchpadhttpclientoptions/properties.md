# LaunchPadHttpClientOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [LaunchPadHttpClientOptions](/LaunchPad/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions.md)
- Kind: `Properties`
- Members: `2`

What the resilience handler LaunchPad adds to every `Http.HttpClient` of the client factory retries ( [StandardResilienceJoint](/LaunchPad/api/rocket.surgery.launchpad.foundation/standardresiliencejoint.md)).

<a id="clients"></a>

## Clients

- Name: `Clients`
- Modifiers: `get`
- Returns: `IDictionary<string, bool>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.195d34d994e3beef3a1e214a8d2b22e2baac1259/foundation/src/Foundation/LaunchPadHttpClientOptions.cs#L23)

The clients that don't do as [LaunchPadHttpClientOptions.RetryUnsafeMethods](/LaunchPad/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions/properties.md#retryunsafemethods) says, by name: whether each retries a request whatever its method. [LaunchPadHttpClientBuilderExtensions.RetryUnsafeMethods(IHttpClientBuilder, bool)](/LaunchPad/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions/methods.md#retryunsafemethods-ihttpclientbuilder-bool) adds a client.

```csharp
public IDictionary<string, bool> Clients { get; }
```

<a id="retryunsafemethods"></a>

## RetryUnsafeMethods

- Name: `RetryUnsafeMethods`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.195d34d994e3beef3a1e214a8d2b22e2baac1259/foundation/src/Foundation/LaunchPadHttpClientOptions.cs)

Whether every client retries a request whatever its method. The default is `false`.

```csharp
public bool RetryUnsafeMethods { get; set; }
```
