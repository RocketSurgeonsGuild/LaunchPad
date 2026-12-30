# ValidationSink Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationSink](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationsink.md)
- Kind: `Properties`
- Members: `3`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="count"></a>

## Count

- Name: `Count`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/foundation/src/Foundation/Validation/ValidationSink.cs#L38)

The number of failures added so far, of any severity. A chain that stops at its first failure compares it before and after a rule.

```csharp
public readonly int Count { get; }
```

<a id="haserrors"></a>

## HasErrors

- Name: `HasErrors`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/foundation/src/Foundation/Validation/ValidationSink.cs)

Whether an error has been added.

```csharp
public readonly bool HasErrors { get; }
```

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/foundation/src/Foundation/Validation/ValidationSink.cs)

The path of the value being validated, which every failure's path starts with. Empty at the root.

```csharp
public readonly string Path { get; }
```
