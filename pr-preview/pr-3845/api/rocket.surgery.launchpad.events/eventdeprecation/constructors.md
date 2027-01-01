# EventDeprecation Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events.md)
- Type: [EventDeprecation](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.events/eventdeprecation.md)
- Kind: `Constructors`
- Members: `1`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.

<a id="constructor"></a>

## EventDeprecation

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/eventing/src/Events/EventDeprecation.cs#L9)

```csharp
public record EventDeprecation
{
    public EventDeprecation()
    {
        // ...
    }
}
```
