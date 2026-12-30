# RequireAnyScopeAttribute Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md)
- Kind: `Methods`
- Members: `2`

Only a caller with at least one of the scopes it names may send the request.

<a id="getrequirements"></a>

## GetRequirements

- Name: `GetRequirements`
- Returns: `IEnumerable<IAuthorizationRequirement>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3698-merge.Sha.13bc0d142a964b73636fa221193f923e2cd9461e/src/Authorization/RequireAnyScopeAttribute.cs#L24)

Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.

```csharp
public sealed class RequireAnyScopeAttribute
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3698-merge.Sha.13bc0d142a964b73636fa221193f923e2cd9461e/src/Authorization/RequireAnyScopeAttribute.cs#L27)

The rule as it is written on the request, which the log and the metrics of a refusal name.

```csharp
public sealed class RequireAnyScopeAttribute
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The rule.
