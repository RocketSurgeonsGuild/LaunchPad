# RuleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation.md)
- Type: [RuleAttribute](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/ruleattribute.md)
- Kind: `Properties`
- Members: `3`

The base of the attributes that put a rule on a member. Each has the name of the rule a `Validate` function declares with `Validation.IMemberRules`2`, and checks the same thing. An application's own derive from it and carry a [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/validationruleattribute.md).

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.a60b15988451e168c2f58fe8f0541d65e1617c8d/src/Foundation/Validation/Rules/RuleAttributes.cs)

The code of the rule's failures, in place of the rule's own.

```csharp
public string? Code { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.a60b15988451e168c2f58fe8f0541d65e1617c8d/src/Foundation/Validation/Rules/RuleAttributes.cs)

The message template of the rule's failures, in place of the rule's own.

```csharp
public string? Message { get; init; }
```

<a id="severity"></a>

## Severity

- Name: `Severity`
- Modifiers: `get; init`
- Returns: [ValidationSeverity](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/validationseverity.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.a60b15988451e168c2f58fe8f0541d65e1617c8d/src/Foundation/Validation/Rules/RuleAttributes.cs)

How serious the rule's failures are.

```csharp
public ValidationSeverity Severity { get; init; }
```
