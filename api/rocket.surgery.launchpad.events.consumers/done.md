# Done

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-beta.748`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.fc9c9d08ee3afc312d343a68b107b1fb302d5837/eventing/src/Events.Consumers/Outcome.cs)
- Implements: `IEquatable<Done>`

The event is handled, and the message is taken off the subscription.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record Done
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.Done>
{
    // ...
}
```

## Constructors

- [Done](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/constructors.md#constructor)

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#clone) : [Done](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done.md)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Done?)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#equals-done) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(Done?, Done?)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#op-equality-done-done) : `bool` `static`
- [op_Inequality(Done?, Done?)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#op-inequality-done-done) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done/methods.md#tostring) : `string` -- Returns a string that represents the current object.
