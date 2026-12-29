# ReceivedEventRejection

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1477`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3599-merge.Sha.d8f993159206a21e5d13c3e09cb36bda1ee0455b/src/Foundation.Events/ReceivedEventRejection.cs)
- Implements: `IUnprocessableEntityResult<Outcome>`

Makes the [Reject](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.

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

- [ReceivedEventRejection](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/receivedeventrejection/constructors.md#constructor)

## Methods

- [Create(UnprocessableEntity)](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/receivedeventrejection/methods.md#create-unprocessableentity) : [Outcome](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.foundation.events/outcome.md) -- Makes the result that carries the validation failures.
