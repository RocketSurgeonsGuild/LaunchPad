# RuleDefaultsAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Type: [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/ruledefaultsattribute.md)
- Kind: `Properties`
- Members: `2`

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.ff1996587d575af8e399654e3affe1b188be58bb/src/Validation/Rules/ValidationRuleAttribute.cs#L43)

The code of the rule's failures.

```csharp
public string Code { get; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.ff1996587d575af8e399654e3affe1b188be58bb/src/Validation/Rules/ValidationRuleAttribute.cs#L48)

The message template of the rule's failures.

```csharp
public string Message { get; }
```
