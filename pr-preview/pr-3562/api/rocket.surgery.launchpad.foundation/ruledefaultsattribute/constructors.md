# RuleDefaultsAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.foundation.md)
- Type: [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3562/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md)
- Kind: `Constructors`
- Members: `1`

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## RuleDefaultsAttribute(string, string)

- Name: `Constructor(string, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3562-merge.Sha.71a03d28916172028d428bb2a1a46f3cd368672d/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L38-L48)

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

```csharp
public sealed class RuleDefaultsAttribute
{
    public RuleDefaultsAttribute(
        string code,
        string message)
    {
        // ...
    }
}
```

## Parameters

- `code` (`string`)
  The code of the rule's failures.
- `message` (`string`)
  The message template of the rule's failures.
