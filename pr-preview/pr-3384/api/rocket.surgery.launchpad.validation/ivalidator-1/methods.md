# IValidator<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Type: [IValidator<T>](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/ivalidator-1.md)
- Kind: `Methods`
- Members: `1`

A class that declares rules for `T`. Its dependencies are its constructor's parameters, and its `IValidator`1.Validate` is read by the generator at build time and never called: the rules it declares are written into the generated `Validation.IValidateAsync`1` of `T`, with every other rule the type has.

<a id="validate"></a>
<a id="validate-ivalidationbuilder-t"></a>

## Validate(IValidationBuilder<T>)

- Name: `Validate(IValidationBuilder<T>)`
- Modifiers: `abstract`

Declares the rules. The body may only call the builder.

```csharp
public interface IValidator<T>
{
    public abstract void Validate(
        IValidationBuilder<T> v)
    {
        // ...
    }
}
```

## Parameters

- `v` ([IValidationBuilder<T>](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1.md))
  The builder.
