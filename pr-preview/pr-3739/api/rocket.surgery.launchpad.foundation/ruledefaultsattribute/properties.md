# RuleDefaultsAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.foundation.md)
- Type: [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md)
- Kind: `Properties`
- Members: `2`

The code and message of a rule, on the method that checks it. The message's placeholders are `{Name}`, `{Value}` and the method's parameters after the value, with a capital: a `max` parameter is `{Max}`.

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L43)

The code of the rule's failures.

```csharp
public string Code { get; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L48)

The message template of the rule's failures.

```csharp
public string Message { get; }
```
