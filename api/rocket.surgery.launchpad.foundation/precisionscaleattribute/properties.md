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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.074a5a1bb1e5d06e77e73c71b7aafc052974fc50/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L332)

The most digits it may have.

```csharp
public int Precision { get; }
```

<a id="scale"></a>

## Scale

- Name: `Scale`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.074a5a1bb1e5d06e77e73c71b7aafc052974fc50/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L337)

The most of them that may follow the decimal point.

```csharp
public int Scale { get; }
```
