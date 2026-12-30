# Outcome Constructors

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/outcome.md)
- Kind: `Constructors`
- Members: `3`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md).

<a id="constructor"></a>
<a id="constructor-done"></a>

## Outcome(Done)

- Name: `Constructor(Done)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events/Outcome.cs)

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

- `value` ([Done](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/done.md))

<a id="constructor-retry"></a>

## Outcome(Retry)

- Name: `Constructor(Retry)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events/Outcome.cs)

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

- `value` ([Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md))

<a id="constructor-reject"></a>

## Outcome(Reject)

- Name: `Constructor(Reject)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events/Outcome.cs)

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

- `value` ([Reject](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/reject.md))
