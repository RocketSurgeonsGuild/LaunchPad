# RuleDefaultsAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3414/api/rocket.surgery.launchpad.foundation.md)
- Type: [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3414/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md)
- Kind: `Constructors`
- Members: `1`

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## RuleDefaultsAttribute(string, string)

- Name: `Constructor(string, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3414-merge.Sha.80ef56c4ac3c53a4edee655f57a8586924a57112/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L38-L48)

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
