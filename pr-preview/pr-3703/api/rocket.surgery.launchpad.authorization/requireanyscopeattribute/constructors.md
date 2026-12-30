# RequireAnyScopeAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3703/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3703/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md)
- Kind: `Constructors`
- Members: `1`

Only a caller with at least one of the scopes it names may send the request.

<a id="constructor"></a>
<a id="constructor-string"></a>

## RequireAnyScopeAttribute(string[])

- Name: `Constructor(string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3703-merge.Sha.da2aa7de46c9d06c8d3d4f0bbc02089e1ca9cc83/src/Authorization/RequireAnyScopeAttribute.cs#L15-L21)

Only a caller with at least one of the scopes it names may send the request.

```csharp
public sealed class RequireAnyScopeAttribute
{
    public RequireAnyScopeAttribute(
        params string[] scopes)
    {
        // ...
    }
}
```

## Parameters

- `scopes` (`string[]`)
  The scopes, at least one.

## Exceptions

- `ArgumentException` -- There is no scope, or one is blank or has white space in it.

## Remarks

Scopes are read as for [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3703/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md).
