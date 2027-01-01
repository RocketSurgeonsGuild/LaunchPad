# RequireScopeAttribute Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md)
- Kind: `Methods`
- Members: `2`

Only a caller with every scope it names may send the request.

<a id="getrequirements"></a>

## GetRequirements

- Name: `GetRequirements`
- Returns: `IEnumerable<IAuthorizationRequirement>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/foundation/src/Authorization/RequireScopeAttribute.cs#L33)

Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.

```csharp
public sealed class RequireScopeAttribute
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements()
    {
        // ...
    }
}
```

## Returns

`IEnumerable<IAuthorizationRequirement>` -- `Authorization.IAuthorizationRequirement` used for authorization.

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/foundation/src/Authorization/RequireScopeAttribute.cs#L36)

The rule as it is written on the request, which the log and the metrics of a refusal name.

```csharp
public sealed class RequireScopeAttribute
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The rule.
