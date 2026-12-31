# RequireScopeAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md)
- Kind: `Constructors`
- Members: `1`

Only a caller with every scope it names may send the request.

<a id="constructor"></a>
<a id="constructor-string"></a>

## RequireScopeAttribute(string[])

- Name: `Constructor(string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3835-merge.Sha.afdea995bfa47550e44fe847a05862ce341c3465/foundation/src/Authorization/RequireScopeAttribute.cs#L24-L30)

Only a caller with every scope it names may send the request.

```csharp
public sealed class RequireScopeAttribute
{
    public RequireScopeAttribute(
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

Scopes are read from the claims `scope` and `scp`, and compared exactly. A caller without any scope claim has the scopes its roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

## Examples

```csharp
[RequireScope("rockets:write")]
public sealed record Request(RocketId Id) : IRequest<Result>;
```
