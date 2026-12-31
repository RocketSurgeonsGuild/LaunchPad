# ValidationRuleAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.foundation/validationruleattribute.md)
- Kind: `Constructors`
- Members: `1`

Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

<a id="constructor"></a>
<a id="constructor-type-string"></a>

## ValidationRuleAttribute(Type, string)

- Name: `Constructor(Type, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3818-merge.Sha.e92107d22bc8fb6a88a2999e2f08307e3cbc9db0/foundation/src/Foundation/Validation/Rules/ValidationRuleAttribute.cs#L17-L27)

Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of `Validation.IMemberRules`2` a `Validate` function calls, and the attribute a member carries. The generator writes a call to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.

```csharp
public sealed class ValidationRuleAttribute
{
    public ValidationRuleAttribute(
        Type type,
        string method)
    {
        // ...
    }
}
```

## Parameters

- `type` (`Type`)
  The type that declares the method.
- `method` (`string`)
  The method's name. Its overloads are chosen as C# chooses them, from the member's type and the arguments.

## Remarks

This is how an application adds a rule of its own: a `static` method that returns `Boolean` (or a `ValueTask<bool>`, for an asynchronous rule) with a [RuleDefaultsAttribute](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.foundation/ruledefaultsattribute.md), and an extension method, an attribute or both pointing at it.
