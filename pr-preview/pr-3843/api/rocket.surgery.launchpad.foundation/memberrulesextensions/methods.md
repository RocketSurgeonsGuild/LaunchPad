# MemberRulesExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation.md)
- Type: [MemberRulesExtensions](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/memberrulesextensions.md)
- Kind: `Methods`
- Members: `40`

The built-in rules of a member, as a `Validate` function declares them. They are never run: the generator reads each call and writes a call to the [Rule](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/rule.md) method its [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/validationruleattribute.md) names.

<a id="emailaddress"></a>
<a id="emailaddress-imemberrules-t-tmember"></a>

## EmailAddress(IMemberRules<T, TMember>)

- Name: `EmailAddress(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L49)

The member must have the shape of an email address.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> EmailAddress<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="empty"></a>
<a id="empty-imemberrules-t-tmember"></a>

## Empty(IMemberRules<T, TMember>)

- Name: `Empty(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L36)

The member must be `null`, the default of its type, white space or a collection with no items.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Empty<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="equal"></a>
<a id="equal-imemberrules-t-tmember-tmember"></a>

## Equal(IMemberRules<T, TMember>, TMember)

- Name: `Equal(IMemberRules<T, TMember>, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must equal a value.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Equal<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="equal-imemberrules-t-tmember-func-t-tmember"></a>

## Equal(IMemberRules<T, TMember>, Func<T, TMember>)

- Name: `Equal(IMemberRules<T, TMember>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must equal another value of the value being validated.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Equal<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="exclusivebetween"></a>
<a id="exclusivebetween-imemberrules-t-tmember-tmember-tmember"></a>
<a id="exclusivebetween-imemberrules-t-tmember-tmember-tmember-cxqpu3"></a>

## ExclusiveBetween(IMemberRules<T, TMember>, TMember, TMember)

- Name: `ExclusiveBetween(IMemberRules<T, TMember>, TMember, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be between two values, neither of which it may equal.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> ExclusiveBetween<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember min,
        TMember max)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `min` (`TMember`)
  The lower bound.
- `max` (`TMember`)
  The upper bound.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="exclusivebetween-imemberrules-t-tmember-tmember-tmember-yq4a69"></a>

## ExclusiveBetween(IMemberRules<T, TMember?>, TMember, TMember)

- Name: `ExclusiveBetween(IMemberRules<T, TMember?>, TMember, TMember)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be between two values, neither of which it may equal, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> ExclusiveBetween<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        TMember min,
        TMember max)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `min` (`TMember`)
  The lower bound.
- `max` (`TMember`)
  The upper bound.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="greaterthan"></a>
<a id="greaterthan-imemberrules-t-tmember-tmember"></a>
<a id="greaterthan-imemberrules-t-tmember-tmember-1rfgzgm"></a>

## GreaterThan(IMemberRules<T, TMember>, TMember)

- Name: `GreaterThan(IMemberRules<T, TMember>, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than a value.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> GreaterThan<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="greaterthan-imemberrules-t-tmember-func-t-tmember"></a>
<a id="greaterthan-imemberrules-t-tmember-func-t-tmember-1gqo1zk"></a>

## GreaterThan(IMemberRules<T, TMember>, Func<T, TMember>)

- Name: `GreaterThan(IMemberRules<T, TMember>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than another value of the value being validated.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> GreaterThan<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="greaterthan-imemberrules-t-tmember-tmember-c7vb2c"></a>

## GreaterThan(IMemberRules<T, TMember?>, TMember)

- Name: `GreaterThan(IMemberRules<T, TMember?>, TMember)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than a value, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> GreaterThan<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="greaterthan-imemberrules-t-tmember-func-t-tmember-gwjuki"></a>

## GreaterThan(IMemberRules<T, TMember?>, Func<T, TMember>)

- Name: `GreaterThan(IMemberRules<T, TMember?>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than another value of the value being validated, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> GreaterThan<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="greaterthanorequalto"></a>
<a id="greaterthanorequalto-imemberrules-t-tmember-tmember"></a>
<a id="greaterthanorequalto-imemberrules-t-tmember-tmember-bmg3is"></a>

## GreaterThanOrEqualTo(IMemberRules<T, TMember>, TMember)

- Name: `GreaterThanOrEqualTo(IMemberRules<T, TMember>, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than or equal to a value.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> GreaterThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="greaterthanorequalto-imemberrules-t-tmember-func-t-tmember"></a>
<a id="greaterthanorequalto-imemberrules-t-tmember-func-t-tmember-av3iwi"></a>

## GreaterThanOrEqualTo(IMemberRules<T, TMember>, Func<T, TMember>)

- Name: `GreaterThanOrEqualTo(IMemberRules<T, TMember>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than or equal to another value of the value being validated.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> GreaterThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="greaterthanorequalto-imemberrules-t-tmember-tmember-ht2vjg"></a>

## GreaterThanOrEqualTo(IMemberRules<T, TMember?>, TMember)

- Name: `GreaterThanOrEqualTo(IMemberRules<T, TMember?>, TMember)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than or equal to a value, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> GreaterThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="greaterthanorequalto-imemberrules-t-tmember-func-t-tmember-189yoe2"></a>

## GreaterThanOrEqualTo(IMemberRules<T, TMember?>, Func<T, TMember>)

- Name: `GreaterThanOrEqualTo(IMemberRules<T, TMember?>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be greater than or equal to another value of the value being validated, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> GreaterThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="inclusivebetween"></a>
<a id="inclusivebetween-imemberrules-t-tmember-tmember-tmember"></a>
<a id="inclusivebetween-imemberrules-t-tmember-tmember-tmember-vlfoph"></a>

## InclusiveBetween(IMemberRules<T, TMember>, TMember, TMember)

- Name: `InclusiveBetween(IMemberRules<T, TMember>, TMember, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be between two values, either of which it may equal.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> InclusiveBetween<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember min,
        TMember max)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `min` (`TMember`)
  The lower bound.
- `max` (`TMember`)
  The upper bound.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="inclusivebetween-imemberrules-t-tmember-tmember-tmember-1mu1px3"></a>

## InclusiveBetween(IMemberRules<T, TMember?>, TMember, TMember)

- Name: `InclusiveBetween(IMemberRules<T, TMember?>, TMember, TMember)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be between two values, either of which it may equal, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> InclusiveBetween<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        TMember min,
        TMember max)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `min` (`TMember`)
  The lower bound.
- `max` (`TMember`)
  The upper bound.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="isinenum"></a>
<a id="isinenum-imemberrules-t-tmember"></a>
<a id="isinenum-imemberrules-t-tmember-1g5thvr"></a>

## IsInEnum(IMemberRules<T, TMember>)

- Name: `IsInEnum(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be a value its enumeration names.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> IsInEnum<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="isinenum-imemberrules-t-tmember-1cljqhp"></a>

## IsInEnum(IMemberRules<T, TMember?>)

- Name: `IsInEnum(IMemberRules<T, TMember?>)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be a value its enumeration names, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> IsInEnum<T, TMember>(
        this IMemberRules<T, TMember?> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="length"></a>
<a id="length-imemberrules-t-tmember-int-int"></a>

## Length(IMemberRules<T, TMember>, int, int)

- Name: `Length(IMemberRules<T, TMember>, int, int)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L81)

The string or collection must have a number of characters or items between two bounds.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Length<T, TMember>(
        this IMemberRules<T, TMember> rules,
        int min,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `min` (`int`)
  The least it may have.
- `max` (`int`)
  The most it may have.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="lessthan"></a>
<a id="lessthan-imemberrules-t-tmember-tmember"></a>
<a id="lessthan-imemberrules-t-tmember-tmember-4skwh3"></a>

## LessThan(IMemberRules<T, TMember>, TMember)

- Name: `LessThan(IMemberRules<T, TMember>, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than a value.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> LessThan<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="lessthan-imemberrules-t-tmember-func-t-tmember"></a>
<a id="lessthan-imemberrules-t-tmember-func-t-tmember-le08bj"></a>

## LessThan(IMemberRules<T, TMember>, Func<T, TMember>)

- Name: `LessThan(IMemberRules<T, TMember>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than another value of the value being validated.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> LessThan<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="lessthan-imemberrules-t-tmember-tmember-11p2gwd"></a>

## LessThan(IMemberRules<T, TMember?>, TMember)

- Name: `LessThan(IMemberRules<T, TMember?>, TMember)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than a value, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> LessThan<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="lessthan-imemberrules-t-tmember-func-t-tmember-17nj2s9"></a>

## LessThan(IMemberRules<T, TMember?>, Func<T, TMember>)

- Name: `LessThan(IMemberRules<T, TMember?>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than another value of the value being validated, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> LessThan<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="lessthanorequalto"></a>
<a id="lessthanorequalto-imemberrules-t-tmember-tmember"></a>
<a id="lessthanorequalto-imemberrules-t-tmember-tmember-1telb9z"></a>

## LessThanOrEqualTo(IMemberRules<T, TMember>, TMember)

- Name: `LessThanOrEqualTo(IMemberRules<T, TMember>, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than or equal to a value.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> LessThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="lessthanorequalto-imemberrules-t-tmember-func-t-tmember"></a>
<a id="lessthanorequalto-imemberrules-t-tmember-func-t-tmember-1j1l7an"></a>

## LessThanOrEqualTo(IMemberRules<T, TMember>, Func<T, TMember>)

- Name: `LessThanOrEqualTo(IMemberRules<T, TMember>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than or equal to another value of the value being validated.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> LessThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="lessthanorequalto-imemberrules-t-tmember-tmember-aktdv7"></a>

## LessThanOrEqualTo(IMemberRules<T, TMember?>, TMember)

- Name: `LessThanOrEqualTo(IMemberRules<T, TMember?>, TMember)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than or equal to a value, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> LessThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="lessthanorequalto-imemberrules-t-tmember-func-t-tmember-15jlt6z"></a>

## LessThanOrEqualTo(IMemberRules<T, TMember?>, Func<T, TMember>)

- Name: `LessThanOrEqualTo(IMemberRules<T, TMember?>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, TMember?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must be less than or equal to another value of the value being validated, when it has one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember?> LessThanOrEqualTo<T, TMember>(
        this IMemberRules<T, TMember?> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, TMember?>`)
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

`IMemberRules<T, TMember?>` -- The rules of the member.

<a id="matches"></a>
<a id="matches-imemberrules-t-tmember-string-regexoptions"></a>

## Matches(IMemberRules<T, TMember>, string, RegexOptions)

- Name: `Matches(IMemberRules<T, TMember>, string, RegexOptions)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L93)

The string must match a regular expression.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Matches<T, TMember>(
        this IMemberRules<T, TMember> rules,
        string pattern,
        RegexOptions options = RegexOptions.None)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `pattern` (`string`)
  The pattern, a constant. It is checked the way the published documents state it, as an ECMA-262 expression: `\d` is 0 to 9, and `$` is the end of the value only. One ECMA-262 can't express is left out of them (LPAD3113).
- `options` (`RegexOptions`) `optional`
  The pattern's options, a constant.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="matches-imemberrules-t-tmember-regex"></a>

## Matches(IMemberRules<T, TMember>, Regex)

- Name: `Matches(IMemberRules<T, TMember>, Regex)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L103)

The string must match a regular expression.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Matches<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Regex pattern)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `pattern` (`Regex`)
  The regular expression: a property or method the regular expression generator writes. It is used as it is, and no document states it.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="maxlength"></a>
<a id="maxlength-imemberrules-t-tmember-int"></a>

## MaxLength(IMemberRules<T, TMember>, int)

- Name: `MaxLength(IMemberRules<T, TMember>, int)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L72)

The string or collection must have at most this many characters or items.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> MaxLength<T, TMember>(
        this IMemberRules<T, TMember> rules,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `max` (`int`)
  The length.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="minlength"></a>
<a id="minlength-imemberrules-t-tmember-int"></a>

## MinLength(IMemberRules<T, TMember>, int)

- Name: `MinLength(IMemberRules<T, TMember>, int)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L64)

The string or collection must have at least this many characters or items.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> MinLength<T, TMember>(
        this IMemberRules<T, TMember> rules,
        int min)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `min` (`int`)
  The length.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="notdefault"></a>
<a id="notdefault-imemberrules-t-tmember"></a>

## NotDefault(IMemberRules<T, TMember>)

- Name: `NotDefault(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L42)

The member must not be the default of its type.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> NotDefault<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="notempty"></a>
<a id="notempty-imemberrules-t-tmember"></a>

## NotEmpty(IMemberRules<T, TMember>)

- Name: `NotEmpty(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L30)

The member must not be `null`, the default of its type, white space or a collection with no items.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> NotEmpty<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="notequal"></a>
<a id="notequal-imemberrules-t-tmember-tmember"></a>

## NotEqual(IMemberRules<T, TMember>, TMember)

- Name: `NotEqual(IMemberRules<T, TMember>, TMember)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must not equal a value.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> NotEqual<T, TMember>(
        this IMemberRules<T, TMember> rules,
        TMember other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`TMember`)
  The value to compare with.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="notequal-imemberrules-t-tmember-func-t-tmember"></a>

## NotEqual(IMemberRules<T, TMember>, Func<T, TMember>)

- Name: `NotEqual(IMemberRules<T, TMember>, Func<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The member must not equal another value of the value being validated.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> NotEqual<T, TMember>(
        this IMemberRules<T, TMember> rules,
        Func<T, TMember> other)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.
- `other` (`Func<T, TMember>`)
  The value to compare with, from the value being validated.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="notnull"></a>
<a id="notnull-imemberrules-t-tmember"></a>

## NotNull(IMemberRules<T, TMember>)

- Name: `NotNull(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L18)

The member must not be `null`.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> NotNull<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="null"></a>
<a id="null-imemberrules-t-tmember"></a>

## Null(IMemberRules<T, TMember>)

- Name: `Null(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L24)

The member must be `null`.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Null<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="precisionscale"></a>
<a id="precisionscale-imemberrules-t-decimal-int-int"></a>
<a id="precisionscale-imemberrules-t-decimal-int-int-nlpyxz"></a>

## PrecisionScale(IMemberRules<T, decimal>, int, int)

- Name: `PrecisionScale(IMemberRules<T, decimal>, int, int)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, decimal>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The number must fit a precision and a scale.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, decimal> PrecisionScale<T>(
        this IMemberRules<T, decimal> rules,
        int precision,
        int scale)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, decimal>`)
  The rules of the member.
- `precision` (`int`)
  The most digits it may have.
- `scale` (`int`)
  The most of them that may follow the decimal point.

## Returns

`IMemberRules<T, decimal>` -- The rules of the member.

<a id="precisionscale-imemberrules-t-decimal-int-int-10wxxbt"></a>

## PrecisionScale(IMemberRules<T, decimal?>, int, int)

- Name: `PrecisionScale(IMemberRules<T, decimal?>, int, int)`
- Modifiers: `extension`
- Returns: `IMemberRules<T, decimal?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs)

The number must fit a precision and a scale, when there is one.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, decimal?> PrecisionScale<T>(
        this IMemberRules<T, decimal?> rules,
        int precision,
        int scale)
    {
        // ...
    }
}
```

## Parameters

- `rules` (`IMemberRules<T, decimal?>`)
  The rules of the member.
- `precision` (`int`)
  The most digits it may have.
- `scale` (`int`)
  The most of them that may follow the decimal point.

## Returns

`IMemberRules<T, decimal?>` -- The rules of the member.

<a id="url"></a>
<a id="url-imemberrules-t-tmember"></a>

## Url(IMemberRules<T, TMember>)

- Name: `Url(IMemberRules<T, TMember>)`
- Modifiers: `extension`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/Rules/MemberRulesExtensions.cs#L56)

The member must be an absolute `http` or `https` URL.

```csharp
public static class MemberRulesExtensions
{
    public static IMemberRules<T, TMember> Url<T, TMember>(
        this IMemberRules<T, TMember> rules)
    {
        // ...
    }
}
```

## Parameters

- `rules` ([IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md))
  The rules of the member.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.
