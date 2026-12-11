# ValidationNotices Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationNotices](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Kind: `Properties`
- Members: `2`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="current"></a>

## Current

- Name: `Current`
- Modifiers: `static` `nullable` `get`
- Returns: [ValidationNotices?](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.249e70b95b5f89023bc8d69867ef991570f784c7/src/Foundation/Validation/ValidationNotices.cs#L22)

The notices of the request being handled, if a transport began them.

```csharp
public static ValidationNotices? Current { get; }
```

<a id="isempty"></a>

## IsEmpty

- Name: `IsEmpty`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.249e70b95b5f89023bc8d69867ef991570f784c7/src/Foundation/Validation/ValidationNotices.cs#L42-L46)

Whether there is nothing to send.

```csharp
public bool IsEmpty { get; }
```
