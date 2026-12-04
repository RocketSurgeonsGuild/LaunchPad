# ExclusiveBetweenAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [ExclusiveBetweenAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute.md)
- Kind: `Properties`
- Members: `2`

The member must be between two constants, neither of which it may equal.

<a id="max"></a>

## Max

- Name: `Max`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs#L293)

The upper bound.

```csharp
public object Max { get; }
```

<a id="min"></a>

## Min

- Name: `Min`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs#L288)

The lower bound.

```csharp
public object Min { get; }
```
