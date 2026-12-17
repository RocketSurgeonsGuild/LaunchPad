# PreconditionFailed Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [PreconditionFailed](/LaunchPad/api/rocket.surgery.launchpad.foundation/preconditionfailed.md)
- Kind: `Constructors`
- Members: `1`

The caller's copy is out of date: the version it sent (an `If-Match` entity tag) is no longer the current one, so the change wasn't made. HTTP 412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`.

<a id="constructor"></a>
<a id="constructor-string"></a>

## PreconditionFailed(string?)

- Name: `Constructor(string?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.4bcd887f85f57fdbeb1ef36953a0d5a07e4a72f2/src/Foundation/Problems.cs#L97)

The caller's copy is out of date: the version it sent (an `If-Match` entity tag) is no longer the current one, so the change wasn't made. HTTP 412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`.

```csharp
public record PreconditionFailed
{
    public PreconditionFailed(
        string? Detail = null)
    {
        // ...
    }
}
```

## Parameters

- `Detail` (`string?`) `optional`
  A human-readable explanation specific to this occurrence of the problem.

## Remarks

[Conflict](/LaunchPad/api/rocket.surgery.launchpad.foundation/conflict.md) is for a request that can't be carried out against data the caller couldn't have known about (a name already taken, a reference that is gone); this is for optimistic concurrency, where the caller loads the value again and retries.
