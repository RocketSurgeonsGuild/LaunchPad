# EventDeprecation Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.md)
- Type: [EventDeprecation](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events/eventdeprecation.md)
- Kind: `Constructors`
- Members: `1`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.

<a id="constructor"></a>

## EventDeprecation

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.f43dd654e4f8cb3da710f5ba1a03c1cb6fb046f8/eventing/src/Events/EventDeprecation.cs#L9)

```csharp
public record EventDeprecation
{
    public EventDeprecation()
    {
        // ...
    }
}
```
