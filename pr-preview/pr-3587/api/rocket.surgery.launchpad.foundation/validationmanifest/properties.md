# ValidationManifest Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationManifest](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation/validationmanifest.md)
- Kind: `Properties`
- Members: `2`

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

<a id="members"></a>

## Members

- Name: `Members`
- Modifiers: `get`
- Returns: [IReadOnlyList<ValidatedMember>](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3587-merge.Sha.c1c504fb07d7a5ad186716671d297322fbb23e9a/src/Foundation/Validation/ValidationManifest.cs#L23)

Its members that have rules.

```csharp
public IReadOnlyList<ValidatedMember> Members { get; }
```

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3587-merge.Sha.c1c504fb07d7a5ad186716671d297322fbb23e9a/src/Foundation/Validation/ValidationManifest.cs#L18)

The type validated.

```csharp
public Type Type { get; }
```
