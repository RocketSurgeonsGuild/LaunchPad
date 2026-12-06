# IMemberRules<T, TMember> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation.md)
- Type: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)
- Kind: `Methods`
- Members: `13`

The rules of one member of `T`, in the order they are declared. The built-in rules are extension methods ( [MemberRulesExtensions](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/memberrulesextensions.md)), and an application adds its own with [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/validationruleattribute.md).

<a id="must"></a>
<a id="must-func-tmember-bool"></a>

## Must(Func<TMember, bool>)

- Name: `Must(Func<TMember, bool>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

A rule of the application's own, over the member's value.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, Must(Func<TMember, bool> predicate)
    {
        // ...
    }
}
```

## Parameters

- `predicate` (`Func<TMember, bool>`)
  What must hold: a lambda or a method.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="must-func-t-tmember-bool"></a>

## Must(Func<T, TMember, bool>)

- Name: `Must(Func<T, TMember, bool>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

A rule of the application's own, over the whole value and the member's value.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, Must(Func<T, TMember, bool> predicate)
    {
        // ...
    }
}
```

## Parameters

- `predicate` (`Func<T, TMember, bool>`)
  What must hold: a lambda or a method.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="mustasync"></a>
<a id="mustasync-func-tmember-cancellationtoken-valuetask-bool"></a>

## MustAsync(Func<TMember, CancellationToken, ValueTask<bool>>)

- Name: `MustAsync(Func<TMember, CancellationToken, ValueTask<bool>>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

An asynchronous rule of the application's own, over the member's value. A type with one is validated asynchronously only.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, MustAsync(Func<TMember, CancellationToken, ValueTask<bool>> predicate)
    {
        // ...
    }
}
```

## Parameters

- `predicate` (`Func<TMember, CancellationToken, ValueTask<bool>>`)
  What must hold: a lambda or a method.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="mustasync-func-t-tmember-cancellationtoken-valuetask-bool"></a>

## MustAsync(Func<T, TMember, CancellationToken, ValueTask<bool>>)

- Name: `MustAsync(Func<T, TMember, CancellationToken, ValueTask<bool>>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

An asynchronous rule of the application's own, over the whole value and the member's value.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, MustAsync(Func<T, TMember, CancellationToken, ValueTask<bool>> predicate)
    {
        // ...
    }
}
```

## Parameters

- `predicate` (`Func<T, TMember, CancellationToken, ValueTask<bool>>`)
  What must hold: a lambda or a method.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="stoponfailure"></a>

## StopOnFailure

- Name: `StopOnFailure`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

The member's rules stop at the first one that fails.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, StopOnFailure()
    {
        // ...
    }
}
```

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="unless"></a>
<a id="unless-func-t-bool"></a>

## Unless(Func<T, bool>)

- Name: `Unless(Func<T, bool>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

The rules declared so far for the member apply only when a condition does not hold.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, Unless(Func<T, bool> condition)
    {
        // ...
    }
}
```

## Parameters

- `condition` (`Func<T, bool>`)
  The condition.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="validatenested"></a>

## ValidateNested

- Name: `ValidateNested`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

Validates the member with the validator of its own type, and puts its failures under the member.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, ValidateNested()
    {
        // ...
    }
}
```

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="validatewith"></a>

## ValidateWith

- Name: `ValidateWith`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

Validates the member with a validator named here.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, ValidateWith<TValidator>()
    {
        // ...
    }
}
```

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="when"></a>
<a id="when-func-t-bool"></a>

## When(Func<T, bool>)

- Name: `When(Func<T, bool>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

The rules declared so far for the member apply only when a condition holds.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, When(Func<T, bool> condition)
    {
        // ...
    }
}
```

## Parameters

- `condition` (`Func<T, bool>`)
  The condition.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="withcode"></a>
<a id="withcode-string"></a>

## WithCode(string)

- Name: `WithCode(string)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

The code of the rule before.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, WithCode(string code)
    {
        // ...
    }
}
```

## Parameters

- `code` (`string`)
  The code, a constant.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="withmessage"></a>
<a id="withmessage-string"></a>

## WithMessage(string)

- Name: `WithMessage(string)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

The message of the rule before, with `{Name}`, `{Value}` and the rule's own placeholders.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, WithMessage(string template)
    {
        // ...
    }
}
```

## Parameters

- `template` (`string`)
  The message template, a constant.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="withname"></a>
<a id="withname-string"></a>

## WithName(string)

- Name: `WithName(string)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

What the messages of the member's rules call it, in place of its name.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, WithName(string name)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string`)
  The name, a constant.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="withseverity"></a>
<a id="withseverity-validationseverity"></a>

## WithSeverity(ValidationSeverity)

- Name: `WithSeverity(ValidationSeverity)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

The severity of the rule before.

```csharp
public interface IMemberRules<T, TMember>
{
    public abstract IMemberRules<T, TMember> IMemberRules<T, WithSeverity(ValidationSeverity severity)
    {
        // ...
    }
}
```

## Parameters

- `severity` ([ValidationSeverity](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/validationseverity.md))
  The severity, a constant.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3401/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.
