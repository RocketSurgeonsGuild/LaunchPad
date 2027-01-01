# Outcome Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/outcome.md)
- Kind: `Constructors`
- Members: `3`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/retry.md), but for a refusal, which means [Reject](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/reject.md) ( [RejectReasons.Refused](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#refused)).

<a id="constructor"></a>
<a id="constructor-done"></a>

## Outcome(Done)

- Name: `Constructor(Done)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/Outcome.cs)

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

- `value` ([Done](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/done.md))

<a id="constructor-retry"></a>

## Outcome(Retry)

- Name: `Constructor(Retry)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/Outcome.cs)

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

- `value` ([Retry](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/retry.md))

<a id="constructor-reject"></a>

## Outcome(Reject)

- Name: `Constructor(Reject)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Consumers/Outcome.cs)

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

- `value` ([Reject](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/reject.md))
