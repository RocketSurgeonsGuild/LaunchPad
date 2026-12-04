# ObjectValidator Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Type: [ObjectValidator](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator.md)
- Kind: `Methods`
- Members: `4`

Validates a value whose type is known only at run time, with the validator registered for that type: what a form component has when all it is given is the model. The registration the generator writes adds one for every validated type, so finding it takes no reflection.

<a id="tryvalidate"></a>
<a id="tryvalidate-iserviceprovider-object-validationresult"></a>

## TryValidate(IServiceProvider, object, ValidationResult)

- Name: `TryValidate(IServiceProvider, object, ValidationResult)`
- Modifiers: `abstract`
- Returns: `bool`

Validates a value, if none of the type's rules waits.

```csharp
public abstract class ObjectValidator
{
    public abstract bool TryValidate(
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationresult.md))
  The rules the value did not meet, when the method returns `true`.

## Returns

`bool` -- `false` when the type is validated asynchronously only: validate it with [ObjectValidator.ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator/methods.md#validateasync-iserviceprovider-object-cancellationtoken).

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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `member` (`string`)
  The member's name.
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationresult.md))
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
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
  The value, of [ObjectValidator.Type](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type).
- `member` (`string`)
  The member's name.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The failures of the member's rules.
