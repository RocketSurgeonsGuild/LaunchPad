# EventDeprecation Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.md)
- Type: [EventDeprecation](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events/eventdeprecation.md)
- Kind: `Constructors`
- Members: `1`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.

<a id="constructor"></a>

## EventDeprecation

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3830-merge.Sha.1a61fa84154b543f7294911efabca922c99cd524/eventing/src/Events/EventDeprecation.cs#L9)

```csharp
public record EventDeprecation
{
    public EventDeprecation()
    {
        // ...
    }
}
```
