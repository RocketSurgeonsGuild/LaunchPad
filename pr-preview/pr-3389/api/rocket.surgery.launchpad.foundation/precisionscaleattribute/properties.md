# PrecisionScaleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation.md)
- Type: [PrecisionScaleAttribute](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation/precisionscaleattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a decimal, must fit a precision and a scale.

<a id="precision"></a>

## Precision

- Name: `Precision`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3389-merge.Sha.9f71d420d8edd7462b69367ee21f4bcc6da4837e/src/Foundation/Validation/Rules/RuleAttributes.cs#L328)

The most digits it may have.

```csharp
public int Precision { get; }
```

<a id="scale"></a>

## Scale

- Name: `Scale`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3389-merge.Sha.9f71d420d8edd7462b69367ee21f4bcc6da4837e/src/Foundation/Validation/Rules/RuleAttributes.cs#L333)

The most of them that may follow the decimal point.

```csharp
public int Scale { get; }
```
