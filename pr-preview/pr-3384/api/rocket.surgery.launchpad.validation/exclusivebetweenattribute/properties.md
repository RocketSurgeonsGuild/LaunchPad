# ExclusiveBetweenAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Type: [ExclusiveBetweenAttribute](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute.md)
- Kind: `Properties`
- Members: `2`

The member must be between two constants, neither of which it may equal.

<a id="max"></a>

## Max

- Name: `Max`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.0c34481475d5bb3056bf5de5af07bbb2b9aba4cd/src/Validation/Rules/RuleAttributes.cs#L293)

The upper bound.

```csharp
public object Max { get; }
```

<a id="min"></a>

## Min

- Name: `Min`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.0c34481475d5bb3056bf5de5af07bbb2b9aba4cd/src/Validation/Rules/RuleAttributes.cs#L288)

The lower bound.

```csharp
public object Min { get; }
```
