# ExclusiveBetweenAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation.md)
- Type: [ExclusiveBetweenAttribute](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute.md)
- Kind: `Properties`
- Members: `2`

The member must be between two constants, neither of which it may equal.

<a id="max"></a>

## Max

- Name: `Max`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3388-merge.Sha.6512c1273e7ea636676c60f3e658a2e162cc5f33/src/Validation/Rules/RuleAttributes.cs#L293)

The upper bound.

```csharp
public object Max { get; }
```

<a id="min"></a>

## Min

- Name: `Min`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3388-merge.Sha.6512c1273e7ea636676c60f3e658a2e162cc5f33/src/Validation/Rules/RuleAttributes.cs#L288)

The lower bound.

```csharp
public object Min { get; }
```
