# PrecisionScaleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.foundation.md)
- Type: [PrecisionScaleAttribute](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.foundation/precisionscaleattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a decimal, must fit a precision and a scale.

<a id="precision"></a>

## Precision

- Name: `Precision`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.a8aec25d86a51cdcb8b5a1ee4cb44ff3ceb4cf8d/src/Foundation/Validation/Rules/RuleAttributes.cs#L332)

The most digits it may have.

```csharp
public int Precision { get; }
```

<a id="scale"></a>

## Scale

- Name: `Scale`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.a8aec25d86a51cdcb8b5a1ee4cb44ff3ceb4cf8d/src/Foundation/Validation/Rules/RuleAttributes.cs#L337)

The most of them that may follow the decimal point.

```csharp
public int Scale { get; }
```
