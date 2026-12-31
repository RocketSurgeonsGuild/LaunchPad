# RequireScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with every scope it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3735-merge.Sha.131c889344004a785d186f1a0cb64c8e7f0b2535/foundation/src/Authorization/RequireScopeAttribute.cs#L30)

The scopes the caller needs, all of them.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
