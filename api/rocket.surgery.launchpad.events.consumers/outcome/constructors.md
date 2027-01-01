# Outcome Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Outcome](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/outcome.md)
- Kind: `Constructors`
- Members: `3`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/retry.md), but for a refusal, which means [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md) ( [RejectReasons.Refused](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#refused)).

<a id="constructor"></a>
<a id="constructor-done"></a>

## Outcome(Done)

- Name: `Constructor(Done)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.Consumers/Outcome.cs)

```csharp
public struct Outcome
{
    public Outcome(
        Done value)
    {
        // ...
    }
}
```

## Parameters

- `value` ([Done](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done.md))

<a id="constructor-retry"></a>

## Outcome(Retry)

- Name: `Constructor(Retry)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.Consumers/Outcome.cs)

```csharp
public struct Outcome
{
    public Outcome(
        Retry value)
    {
        // ...
    }
}
```

## Parameters

- `value` ([Retry](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/retry.md))

<a id="constructor-reject"></a>

## Outcome(Reject)

- Name: `Constructor(Reject)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.Consumers/Outcome.cs)

```csharp
public struct Outcome
{
    public Outcome(
        Reject value)
    {
        // ...
    }
}
```

## Parameters

- `value` ([Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md))
