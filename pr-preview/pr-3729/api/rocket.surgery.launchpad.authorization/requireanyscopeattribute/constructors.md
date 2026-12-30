# RequireAnyScopeAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md)
- Kind: `Constructors`
- Members: `1`

Only a caller with at least one of the scopes it names may send the request.

<a id="constructor"></a>
<a id="constructor-string"></a>

## RequireAnyScopeAttribute(string[])

- Name: `Constructor(string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/foundation/src/Authorization/RequireAnyScopeAttribute.cs#L15-L21)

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

Scopes are read as for [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md).
