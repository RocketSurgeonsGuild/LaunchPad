# EventTypeNames Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventTypeNames](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/eventtypenames.md)
- Kind: `Methods`
- Members: `1`

Names the closed types of a generic event, which LaunchPad's analyzer doesn't know where the event is declared. The code it writes calls it.

<a id="of"></a>
<a id="of-type"></a>

## Of(Type)

- Name: `Of(Type)`
- Modifiers: `static`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Foundation/Events/EventTypeNames.cs#L21-L28)

The name of an event without a name of its own: `ChangedOfRocket` for `Changed<Rocket>`, as an event host lists it.

```csharp
public static class EventTypeNames
{
    public static string Of(
        Type type)
    {
        // ...
    }
}
```

## Parameters

- `type` (`Type`)
  The event's type.

## Returns

`string` -- The name.
