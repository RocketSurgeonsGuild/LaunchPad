# EventDeprecation

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1441`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3547-merge.Sha.87c4771f428b07f92dfc6091c3ef96dcd5743924/src/Foundation/Events/EventDeprecation.cs)
- Implements: `IEquatable<EventDeprecation>`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a [DeprecatedAttribute](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/deprecatedattribute.md) with its dates.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record EventDeprecation
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.EventDeprecation>
{
    // ...
}
```

## Constructors

- [EventDeprecation](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/constructors.md#constructor)

## Properties

- [Date](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/properties.md#date) : `string?` `get; init` -- The day the event is deprecated from, `yyyy-MM-dd`, at midnight UTC.
- [Link](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/properties.md#link) : `string?` `get; init` -- Where a reader learns about the deprecation and what replaces the event.
- [Message](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/properties.md#message) : `string?` `get; init` -- The message of the `[Obsolete]`.
- [Sunset](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/properties.md#sunset) : `string?` `get; init` -- The day the event is no longer sent, `yyyy-MM-dd`, at midnight UTC.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#clone) : [EventDeprecation](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(EventDeprecation?)](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#equals-eventdeprecation) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(EventDeprecation?, EventDeprecation?)](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#op-equality-eventdeprecation-eventdeprecation) : `bool` `static`
- [op_Inequality(EventDeprecation?, EventDeprecation?)](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#op-inequality-eventdeprecation-eventdeprecation) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.foundation/eventdeprecation/methods.md#tostring) : `string` -- Returns a string that represents the current object.
