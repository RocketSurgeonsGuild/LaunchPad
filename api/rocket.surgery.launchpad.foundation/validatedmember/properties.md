# ValidatedMember Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedMember](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Kind: `Properties`
- Members: `2`

A member and its rules.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6e3d2aadc325bd9afb2e15d814d30d3e40cb86f8/src/Foundation/Validation/ValidationManifest.cs#L40)

The member's name.

```csharp
public string Name { get; }
```

<a id="rules"></a>

## Rules

- Name: `Rules`
- Modifiers: `get`
- Returns: [IReadOnlyList<ValidatedRule>](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6e3d2aadc325bd9afb2e15d814d30d3e40cb86f8/src/Foundation/Validation/ValidationManifest.cs#L45)

The rules.

```csharp
public IReadOnlyList<ValidatedRule> Rules { get; }
```
