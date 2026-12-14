# LengthAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3458/api/rocket.surgery.launchpad.foundation.md)
- Type: [LengthAttribute](/LaunchPad/pr-preview/pr-3458/api/rocket.surgery.launchpad.foundation/lengthattribute.md)
- Kind: `Properties`
- Members: `2`

The member, a string or a collection, must have a number of characters or items between two bounds.

<a id="max"></a>

## Max

- Name: `Max`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3458-merge.Sha.a90778bbf691af54c4c9b74980b477e544ea3f9b/src/Foundation/Validation/Rules/RuleAttributes.cs#L253)

The most it may have.

```csharp
public int Max { get; }
```

<a id="min"></a>

## Min

- Name: `Min`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3458-merge.Sha.a90778bbf691af54c4c9b74980b477e544ea3f9b/src/Foundation/Validation/Rules/RuleAttributes.cs#L248)

The least it may have.

```csharp
public int Min { get; }
```
