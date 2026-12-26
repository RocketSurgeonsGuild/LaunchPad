# PrecisionScaleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [PrecisionScaleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/precisionscaleattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a decimal, must fit a precision and a scale.

<a id="precision"></a>

## Precision

- Name: `Precision`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.8d09f001aa04b6ed1c605c9f06274e58e09c8241/src/Foundation/Validation/Rules/RuleAttributes.cs#L328)

The most digits it may have.

```csharp
public int Precision { get; }
```

<a id="scale"></a>

## Scale

- Name: `Scale`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.8d09f001aa04b6ed1c605c9f06274e58e09c8241/src/Foundation/Validation/Rules/RuleAttributes.cs#L333)

The most of them that may follow the decimal point.

```csharp
public int Scale { get; }
```
