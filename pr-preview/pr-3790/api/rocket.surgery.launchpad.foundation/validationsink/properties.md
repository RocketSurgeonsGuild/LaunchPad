# ValidationSink Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationSink](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/validationsink.md)
- Kind: `Properties`
- Members: `5`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="count"></a>

## Count

- Name: `Count`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/ValidationSink.cs)

The number of failures added so far, of any severity, those included that didn't fit in the result. A chain that stops at its first failure compares it before and after a rule.

```csharp
public readonly int Count { get; }
```

<a id="haserrors"></a>

## HasErrors

- Name: `HasErrors`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/ValidationSink.cs)

Whether an error has been added.

```csharp
public readonly bool HasErrors { get; }
```

<a id="iscut"></a>

## IsCut

- Name: `IsCut`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/ValidationSink.cs)

Whether there were more failures than [ValidationLimits.MaxFailures](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailures), so the result ends with an entry that says so.

```csharp
public readonly bool IsCut { get; }
```

<a id="isdone"></a>

## IsDone

- Name: `IsDone`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/ValidationSink.cs#L46)

Whether nothing that is still to be checked can change the answer: the value is rejected, and no more failures fit in the result. The generated validators ask before each member and each item of a collection.

```csharp
public readonly bool IsDone { get; }
```

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/Validation/ValidationSink.cs)

The path of the value being validated, which every failure's path starts with. Empty at the root.

```csharp
public readonly string Path { get; }
```
