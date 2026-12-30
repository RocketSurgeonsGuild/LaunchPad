# Outcome Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Outcome](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/outcome.md)
- Kind: `Constructors`
- Members: `3`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/retry.md).

<a id="constructor"></a>
<a id="constructor-done"></a>

## Outcome(Done)

- Name: `Constructor(Done)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/Foundation.Events/Outcome.cs)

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

- `value` ([Done](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/done.md))

<a id="constructor-retry"></a>

## Outcome(Retry)

- Name: `Constructor(Retry)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/Foundation.Events/Outcome.cs)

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

- `value` ([Retry](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/retry.md))

<a id="constructor-reject"></a>

## Outcome(Reject)

- Name: `Constructor(Reject)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/Foundation.Events/Outcome.cs)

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

- `value` ([Reject](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.events/reject.md))
