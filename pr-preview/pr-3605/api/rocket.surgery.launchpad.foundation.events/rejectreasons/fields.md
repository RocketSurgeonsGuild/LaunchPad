# RejectReasons Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [RejectReasons](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation.events/rejectreasons.md)
- Kind: `Fields`
- Members: `3`

The reasons LaunchPad itself rejects a received event for, before its handler sees it.

<a id="invalid"></a>

## Invalid

- Name: `Invalid`
- Modifiers: `static` `const`
- Returns: `string`

The event doesn't meet the rules of its validator.

```csharp
public const static string Invalid
```

<a id="unknownevent"></a>

## UnknownEvent

- Name: `UnknownEvent`
- Modifiers: `static` `const`
- Returns: `string`

The message carries another event than the one the subscription is for, or doesn't say which.

```csharp
public const static string UnknownEvent
```

<a id="unreadable"></a>

## Unreadable

- Name: `Unreadable`
- Modifiers: `static` `const`
- Returns: `string`

The body of the message is not the event as JSON.

```csharp
public const static string Unreadable
```
