# IValidateMembers<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation.md)
- Type: [IValidateMembers<T>](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/ivalidatemembers-1.md)
- Kind: `Methods`
- Members: `3`

Validates one member of a `T` at a time: what a form does when a field changes. Every generated validator is one.

<a id="findnested"></a>
<a id="findnested-t-validatedfields"></a>

## FindNested(T, ValidatedFields)

- Name: `FindNested(T, ValidatedFields)`
- Modifiers: `virtual`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3806-merge.Sha.181f99985af6ed6790984798182fc3a4d8262c47/foundation/src/Foundation/Validation/IValidateMembers.cs#L39)

Adds the objects in a value that are validated with it, so that a form can tell which input a failure is about. A validator that validates none adds nothing.

```csharp
public interface IValidateMembers<T>
{
    public virtual void FindNested(
        T value,
        ValidatedFields fields)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
  The value.
- `fields` ([ValidatedFields](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedfields.md))
  Where to add them.

<a id="tryvalidatemember"></a>
<a id="tryvalidatemember-t-string-validationresult"></a>

## TryValidateMember(T, string, ValidationResult)

- Name: `TryValidateMember(T, string, ValidationResult)`
- Modifiers: `abstract`
- Returns: `bool`

Validates one member, if none of its rules waits.

```csharp
public interface IValidateMembers<T>
{
    public abstract bool TryValidateMember(
        T value,
        string member,
        out ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
  The value the member is of.
- `member` (`string`)
  The member's name.
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validationresult.md))
  The failures of the member's rules, when the method returns `true`.

## Returns

`bool` -- `false` when a rule of the member is asynchronous: validate it with `IValidateMembers`1.ValidateMemberAsync`.

<a id="validatememberasync"></a>
<a id="validatememberasync-t-string-cancellationtoken"></a>

## ValidateMemberAsync(T, string, CancellationToken)

- Name: `ValidateMemberAsync(T, string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ValidationResult>`

Validates one member.

```csharp
public interface IValidateMembers<T>
{
    public abstract ValueTask<ValidationResult> ValidateMemberAsync(
        T value,
        string member,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
  The value the member is of.
- `member` (`string`)
  The member's name.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The failures of the member's rules.
