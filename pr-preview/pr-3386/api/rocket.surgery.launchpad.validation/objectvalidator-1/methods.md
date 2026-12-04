# ObjectValidator<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Type: [ObjectValidator<T>](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator-1.md)
- Kind: `Methods`
- Members: `4`

The [ObjectValidator](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a `T`: it asks the services for the type's `Validation.IValidateAsync`1` and `Validation.IValidateMembers`1`.

<a id="tryvalidate"></a>
<a id="tryvalidate-iserviceprovider-object-validationresult"></a>

## TryValidate(IServiceProvider, object, ValidationResult)

- Name: `TryValidate(IServiceProvider, object, ValidationResult)`
- Modifiers: `override`
- Returns: `bool`

Validates a value, if none of the type's rules waits.

```csharp
public sealed class ObjectValidator<T>
{
    public override bool TryValidate(
        IServiceProvider services,
        object value,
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationresult.md))
  The rules the value did not meet, when the method returns `true`.

## Returns

`bool` -- `false` when the type is validated asynchronously only: validate it with [ObjectValidator.ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/methods.md#validateasync-iserviceprovider-object-cancellationtoken).

<a id="tryvalidatemember"></a>
<a id="tryvalidatemember-iserviceprovider-object-string-validationresult"></a>

## TryValidateMember(IServiceProvider, object, string, ValidationResult)

- Name: `TryValidateMember(IServiceProvider, object, string, ValidationResult)`
- Modifiers: `override`
- Returns: `bool`

Validates one member of a value, if none of its rules waits.

```csharp
public sealed class ObjectValidator<T>
{
    public override bool TryValidateMember(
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `member` (`string`)
  The member's name.
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationresult.md))
  The failures of the member's rules, when the method returns `true`.

## Returns

`bool` -- `false` when a rule of the member is asynchronous.

<a id="validateasync"></a>
<a id="validateasync-iserviceprovider-object-cancellationtoken"></a>

## ValidateAsync(IServiceProvider, object, CancellationToken)

- Name: `ValidateAsync(IServiceProvider, object, CancellationToken)`
- Modifiers: `override`
- Returns: `ValueTask<ValidationResult>`

Validates a value.

```csharp
public sealed class ObjectValidator<T>
{
    public override ValueTask<ValidationResult> ValidateAsync(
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The rules the value did not meet.

<a id="validatememberasync"></a>
<a id="validatememberasync-iserviceprovider-object-string-cancellationtoken"></a>

## ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)

- Name: `ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)`
- Modifiers: `override`
- Returns: `ValueTask<ValidationResult>`

Validates one member of a value.

```csharp
public sealed class ObjectValidator<T>
{
    public override ValueTask<ValidationResult> ValidateMemberAsync(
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `member` (`string`)
  The member's name.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The failures of the member's rules.
