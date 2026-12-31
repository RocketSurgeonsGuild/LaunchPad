# RuleDefaultsAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.foundation.md)
- Type: [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md)
- Kind: `Properties`
- Members: `2`

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3747-merge.Sha.4f280792f64bbc6e9004be5d37f1a901533d8404/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L43)

The code of the rule's failures.

```csharp
public string Code { get; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3747-merge.Sha.4f280792f64bbc6e9004be5d37f1a901533d8404/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L48)

The message template of the rule's failures.

```csharp
public string Message { get; }
```
