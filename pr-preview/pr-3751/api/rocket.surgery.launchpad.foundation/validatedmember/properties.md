# ValidatedMember Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3751/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedMember](/LaunchPad/pr-preview/pr-3751/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Kind: `Properties`
- Members: `2`

A member and its rules.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3751-merge.Sha.576bab15f50b22febd8b7180d70d7968248a8e5d/foundation/src/Foundation/Validation/ValidationManifest.cs#L40)

The member's name.

```csharp
public string Name { get; }
```

<a id="rules"></a>

## Rules

- Name: `Rules`
- Modifiers: `get`
- Returns: [IReadOnlyList<ValidatedRule>](/LaunchPad/pr-preview/pr-3751/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3751-merge.Sha.576bab15f50b22febd8b7180d70d7968248a8e5d/foundation/src/Foundation/Validation/ValidationManifest.cs#L45)

The rules.

```csharp
public IReadOnlyList<ValidatedRule> Rules { get; }
```
