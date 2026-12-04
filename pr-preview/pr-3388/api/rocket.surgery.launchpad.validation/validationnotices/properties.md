# ValidationNotices Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/validationnotices.md)
- Kind: `Properties`
- Members: `2`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="current"></a>

## Current

- Name: `Current`
- Modifiers: `static` `nullable` `get`
- Returns: [ValidationNotices?](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/validationnotices.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3388-merge.Sha.6512c1273e7ea636676c60f3e658a2e162cc5f33/src/Validation/ValidationNotices.cs#L22)

The notices of the request being handled, if a transport began them.

```csharp
public static ValidationNotices? Current { get; }
```

<a id="isempty"></a>

## IsEmpty

- Name: `IsEmpty`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3388-merge.Sha.6512c1273e7ea636676c60f3e658a2e162cc5f33/src/Validation/ValidationNotices.cs#L42-L46)

Whether there is nothing to send.

```csharp
public bool IsEmpty { get; }
```
