# AccessRuleAttribute Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization.md)
- Type: [AccessRuleAttribute](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization/accessruleattribute.md)
- Kind: `Methods`
- Members: `1`

States who may send a request. It is the base of [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md), [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md), [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md) and [RequireSignedInAttribute](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization/requiresignedinattribute.md).

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `abstract` `override`
- Returns: `string`

The rule as it is written on the request, which the log and the metrics of a refusal name.

```csharp
public abstract class AccessRuleAttribute
{
    public abstract override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The rule.
