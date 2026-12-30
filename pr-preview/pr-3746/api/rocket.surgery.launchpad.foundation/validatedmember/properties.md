# ValidatedMember Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedMember](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Kind: `Properties`
- Members: `2`

A member and its rules.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/foundation/src/Foundation/Validation/ValidationManifest.cs#L40)

The member's name.

```csharp
public string Name { get; }
```

<a id="rules"></a>

## Rules

- Name: `Rules`
- Modifiers: `get`
- Returns: [IReadOnlyList<ValidatedRule>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/foundation/src/Foundation/Validation/ValidationManifest.cs#L45)

The rules.

```csharp
public IReadOnlyList<ValidatedRule> Rules { get; }
```
