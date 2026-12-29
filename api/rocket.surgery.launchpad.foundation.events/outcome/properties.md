# Outcome Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Outcome](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome.md)
- Kind: `Properties`
- Members: `1`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/done.md), [Retry](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry.md) or [Reject](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/reject.md). A handler that throws means [Retry](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry.md).

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `nullable` `get`
- Returns: `object?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.11ce9f673da14456625619a8a5431833dc87b902/src/Foundation.Events/Outcome.cs#L7-L8)

```csharp
public object? Value { get; }
```
