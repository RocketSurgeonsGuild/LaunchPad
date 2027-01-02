# RequireAnyScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with at least one of the scopes it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/foundation/src/Authorization/RequireAnyScopeAttribute.cs#L21)

The scopes of which the caller needs one.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
