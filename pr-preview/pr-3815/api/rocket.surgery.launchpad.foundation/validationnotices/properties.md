# ValidationNotices Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Kind: `Properties`
- Members: `3`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="current"></a>

## Current

- Name: `Current`
- Modifiers: `static` `nullable` `get`
- Returns: [ValidationNotices?](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/ValidationNotices.cs#L29)

The notices of the request being handled, if a transport began them.

```csharp
public static ValidationNotices? Current { get; }
```

<a id="isempty"></a>

## IsEmpty

- Name: `IsEmpty`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/ValidationNotices.cs#L50-L54)

Whether there is nothing to send.

```csharp
public bool IsEmpty { get; }
```

<a id="limits"></a>

## Limits

- Name: `Limits`
- Modifiers: `get`
- Returns: [ValidationLimits](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/ValidationNotices.cs)

How many notices there are at most, and the sizes of what the transport answers with.

```csharp
public ValidationLimits Limits { get; }
```
