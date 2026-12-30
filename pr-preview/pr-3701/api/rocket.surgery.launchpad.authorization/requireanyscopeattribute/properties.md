# RequireAnyScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3701/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3701/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with at least one of the scopes it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3701-merge.Sha.d3cb52069bd4861649f4848ded2358508ef7b92c/src/Authorization/RequireAnyScopeAttribute.cs#L21)

The scopes of which the caller needs one.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
