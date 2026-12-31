# ValidationRuleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationruleattribute.md)
- Kind: `Properties`
- Members: `2`

Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

<a id="method"></a>

## Method

- Name: `Method`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L27)

The method's name.

```csharp
public string Method { get; }
```

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L22)

The type that declares the method.

```csharp
public Type Type { get; }
```
