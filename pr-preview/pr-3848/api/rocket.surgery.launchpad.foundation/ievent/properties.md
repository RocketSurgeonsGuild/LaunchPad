# IEvent Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation.md)
- Type: [IEvent](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/ievent.md)
- Kind: `Properties`
- Members: `1`

Something that happened, which an application publishes and its event hosts send.

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `static` `abstract` `get`
- Returns: `string`

The event's name on every transport: the `Name` of its `[Event]`, or the type's name with the names of the types it is nested in before it.

```csharp
public static abstract string EventName { get; }
```
