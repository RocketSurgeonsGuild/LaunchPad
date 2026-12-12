# ValidationManifest Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationManifest](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/validationmanifest.md)
- Kind: `Properties`
- Members: `2`

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

<a id="members"></a>

## Members

- Name: `Members`
- Modifiers: `get`
- Returns: [IReadOnlyList<ValidatedMember>](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3421-merge.Sha.05e74428d43416e86a99d66983e2869b30f5d596/src/Foundation/Validation/ValidationManifest.cs#L23)

Its members that have rules.

```csharp
public IReadOnlyList<ValidatedMember> Members { get; }
```

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3421-merge.Sha.05e74428d43416e86a99d66983e2869b30f5d596/src/Foundation/Validation/ValidationManifest.cs#L18)

The type validated.

```csharp
public Type Type { get; }
```
