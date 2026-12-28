# ValidationSink Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3533/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationSink](/LaunchPad/pr-preview/pr-3533/api/rocket.surgery.launchpad.foundation/validationsink.md)
- Kind: `Properties`
- Members: `3`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="count"></a>

## Count

- Name: `Count`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3533-merge.Sha.48d8735a52707f83f836bbd1221c5aee8bdaf1c1/src/Foundation/Validation/ValidationSink.cs#L38)

The number of failures added so far, of any severity. A chain that stops at its first failure compares it before and after a rule.

```csharp
public readonly int Count { get; }
```

<a id="haserrors"></a>

## HasErrors

- Name: `HasErrors`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3533-merge.Sha.48d8735a52707f83f836bbd1221c5aee8bdaf1c1/src/Foundation/Validation/ValidationSink.cs)

Whether an error has been added.

```csharp
public readonly bool HasErrors { get; }
```

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3533-merge.Sha.48d8735a52707f83f836bbd1221c5aee8bdaf1c1/src/Foundation/Validation/ValidationSink.cs)

The path of the value being validated, which every failure's path starts with. Empty at the root.

```csharp
public readonly string Path { get; }
```
