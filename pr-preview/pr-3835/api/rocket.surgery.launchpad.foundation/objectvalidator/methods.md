# ObjectValidator Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation.md)
- Type: [ObjectValidator](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/objectvalidator.md)
- Kind: `Methods`
- Members: `4`

Validates a value whose type is known only at run time, with the validator registered for that type: what a form component has when all it is given is the model. The registration the generator writes adds one for every validated type, so finding it takes no reflection.

<a id="fields"></a>
<a id="fields-iserviceprovider-object"></a>

## Fields(IServiceProvider, object)

- Name: `Fields(IServiceProvider, object)`
- Returns: [ValidatedFields](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/validatedfields.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3835-merge.Sha.afdea995bfa47550e44fe847a05862ce341c3465/foundation/src/Foundation/Validation/ObjectValidator.cs#L53-L55)

The fields of a value and of the objects in it.

```csharp
public abstract class ObjectValidator
{
    public ValidatedFields Fields(
        IServiceProvider services,
        object value)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  Where the type's validator is found.
- `value` (`object`)
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/objectvalidator/properties.md#type).

## Returns

[ValidatedFields](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/validatedfields.md) -- The fields, which find the objects in the value when one is first asked for.

<a id="tryvalidatemember"></a>
<a id="tryvalidatemember-iserviceprovider-object-string-validationresult"></a>

## TryValidateMember(IServiceProvider, object, string, ValidationResult)

- Name: `TryValidateMember(IServiceProvider, object, string, ValidationResult)`
- Modifiers: `abstract`
- Returns: `bool`

Validates one member of a value, if none of its rules waits.

```csharp
public abstract class ObjectValidator
{
    public abstract bool TryValidateMember(
        IServiceProvider services,
        object value,
        string member,
        out ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  Where the type's validator is found.
- `value` (`object`)
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/objectvalidator/properties.md#type).
- `member` (`string`)
  The member's name.
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/validationresult.md))
  The failures of the member's rules, when the method returns `true`.

## Returns

`bool` -- `false` when a rule of the member is asynchronous.

<a id="validateasync"></a>
<a id="validateasync-iserviceprovider-object-cancellationtoken"></a>

## ValidateAsync(IServiceProvider, object, CancellationToken)

- Name: `ValidateAsync(IServiceProvider, object, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ValidationResult>`

Validates a value.

```csharp
public abstract class ObjectValidator
{
    public abstract ValueTask<ValidationResult> ValidateAsync(
        IServiceProvider services,
        object value,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  Where the type's validator is found: the services of the scope the value is validated in.
- `value` (`object`)
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/objectvalidator/properties.md#type).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The rules the value did not meet.

<a id="validatememberasync"></a>
<a id="validatememberasync-iserviceprovider-object-string-cancellationtoken"></a>

## ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)

- Name: `ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ValidationResult>`

Validates one member of a value.

```csharp
public abstract class ObjectValidator
{
    public abstract ValueTask<ValidationResult> ValidateMemberAsync(
        IServiceProvider services,
        object value,
        string member,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  Where the type's validator is found.
- `value` (`object`)
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/objectvalidator/properties.md#type).
- `member` (`string`)
  The member's name.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The failures of the member's rules.
