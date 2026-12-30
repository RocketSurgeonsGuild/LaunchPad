# ReceivedEventRejection

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.685`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/Foundation.Events/ReceivedEventRejection.cs)
- Implements: `IUnprocessableEntityResult<Outcome>`

Makes the [Reject](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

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

- [ReceivedEventRejection](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/receivedeventrejection/constructors.md#constructor)

## Methods

- [Create(UnprocessableEntity)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/receivedeventrejection/methods.md#create-unprocessableentity) : [Outcome](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome.md) -- Makes the result that carries the validation failures.
