# RejectReasons Fields

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [RejectReasons](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/rejectreasons.md)
- Kind: `Fields`
- Members: `4`

The reasons LaunchPad itself rejects a received event for.

<a id="invalid"></a>

## Invalid

- Name: `Invalid`
- Modifiers: `static` `const`
- Returns: `string`

The event doesn't meet the rules of its validator.

```csharp
public const static string Invalid
```

<a id="refused"></a>

## Refused

- Name: `Refused`
- Modifiers: `static` `const`
- Returns: `string`

A request the handler sent was refused, as its caller may not send it, or the event itself was. The handler let the `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException` through.

```csharp
public const static string Refused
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
