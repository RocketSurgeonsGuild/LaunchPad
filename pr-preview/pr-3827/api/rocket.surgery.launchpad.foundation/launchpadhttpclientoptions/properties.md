# LaunchPadHttpClientOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation.md)
- Type: [LaunchPadHttpClientOptions](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions.md)
- Kind: `Properties`
- Members: `2`

What the resilience handler LaunchPad adds to every `Http.HttpClient` of the client factory retries ( [StandardResilienceJoint](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/standardresiliencejoint.md)).

<a id="clients"></a>

## Clients

- Name: `Clients`
- Modifiers: `get`
- Returns: `IDictionary<string, bool>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/Foundation/LaunchPadHttpClientOptions.cs#L23)

The clients that don't do as [LaunchPadHttpClientOptions.RetryUnsafeMethods](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions/properties.md#retryunsafemethods) says, by name: whether each retries a request whatever its method. [LaunchPadHttpClientBuilderExtensions.RetryUnsafeMethods(IHttpClientBuilder, bool)](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/launchpadhttpclientbuilderextensions/methods.md#retryunsafemethods-ihttpclientbuilder-bool) adds a client.

```csharp
public IDictionary<string, bool> Clients { get; }
```

<a id="retryunsafemethods"></a>

## RetryUnsafeMethods

- Name: `RetryUnsafeMethods`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/Foundation/LaunchPadHttpClientOptions.cs)

Whether every client retries a request whatever its method. The default is `false`.

```csharp
public bool RetryUnsafeMethods { get; set; }
```
