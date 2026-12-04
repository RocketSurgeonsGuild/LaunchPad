# IValidate<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Type: [IValidate<T>](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ivalidate-1.md)
- Kind: `Methods`
- Members: `1`

Validates a `T` synchronously. Only a type with no asynchronous rule has one: asking for the `Validation.IValidate`1` of a type that has an asynchronous rule is a build error.

<a id="validate"></a>
<a id="validate-t"></a>

## Validate(T)

- Name: `Validate(T)`
- Modifiers: `abstract`
- Returns: [ValidationResult](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationresult.md)

Validates a value.

```csharp
public interface IValidate<T>
{
    public abstract ValidationResult Validate(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
  The value.

## Returns

[ValidationResult](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationresult.md) -- The rules the value did not meet.
