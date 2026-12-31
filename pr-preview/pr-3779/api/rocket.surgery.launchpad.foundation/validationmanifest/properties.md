# ValidationManifest Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationManifest](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.foundation/validationmanifest.md)
- Kind: `Properties`
- Members: `2`

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

<a id="members"></a>

## Members

- Name: `Members`
- Modifiers: `get`
- Returns: [IReadOnlyList<ValidatedMember>](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/Foundation/Validation/ValidationManifest.cs#L23)

Its members that have rules.

```csharp
public IReadOnlyList<ValidatedMember> Members { get; }
```

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/Foundation/Validation/ValidationManifest.cs#L18)

The type validated.

```csharp
public Type Type { get; }
```
