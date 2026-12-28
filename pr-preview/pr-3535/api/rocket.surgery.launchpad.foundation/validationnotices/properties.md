# ValidationNotices Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Kind: `Properties`
- Members: `2`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="current"></a>

## Current

- Name: `Current`
- Modifiers: `static` `nullable` `get`
- Returns: [ValidationNotices?](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3535-merge.Sha.bab81c7c13be83c65b8ccb62f61256f7dd81dd02/src/Foundation/Validation/ValidationNotices.cs#L22)

The notices of the request being handled, if a transport began them.

```csharp
public static ValidationNotices? Current { get; }
```

<a id="isempty"></a>

## IsEmpty

- Name: `IsEmpty`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3535-merge.Sha.bab81c7c13be83c65b8ccb62f61256f7dd81dd02/src/Foundation/Validation/ValidationNotices.cs#L42-L46)

Whether there is nothing to send.

```csharp
public bool IsEmpty { get; }
```
