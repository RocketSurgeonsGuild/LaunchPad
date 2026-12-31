# ReceivedEventRejection

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-beta.738`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ae30436d5c5fae118a52ff70eb30877f431860ff/eventing/src/Events.Consumers/ReceivedEventRejection.cs)
- Implements: `IUnprocessableEntityResult<Outcome>`

Makes the [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class ReceivedEventRejection
    : Rocket.Surgery.LaunchPad.Foundation.IUnprocessableEntityResult<Rocket.Surgery.LaunchPad.Events.Outcome>
{
    // ...
}
```

## Constructors

- [ReceivedEventRejection](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/receivedeventrejection/constructors.md#constructor)

## Methods

- [Create(UnprocessableEntity)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/receivedeventrejection/methods.md#create-unprocessableentity) : [Outcome](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/outcome.md) -- Makes the result that carries the validation failures.
