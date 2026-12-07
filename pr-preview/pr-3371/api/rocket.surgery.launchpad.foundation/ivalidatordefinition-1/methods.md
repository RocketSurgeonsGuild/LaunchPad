# IValidatorDefinition<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3371/api/rocket.surgery.launchpad.foundation.md)
- Type: [IValidatorDefinition<T>](/LaunchPad/pr-preview/pr-3371/api/rocket.surgery.launchpad.foundation/ivalidatordefinition-1.md)
- Kind: `Methods`
- Members: `1`

A class that declares rules for `T`. Its dependencies are its constructor's parameters, and its `IValidatorDefinition`1.Validate` is read by the generator at build time and never called: the rules it declares are written into the generated `Validation.IValidator`1` of `T`, with every other rule the type has.

<a id="validate"></a>
<a id="validate-ivalidationbuilder-t"></a>

## Validate(IValidationBuilder<T>)

- Name: `Validate(IValidationBuilder<T>)`
- Modifiers: `abstract`

Declares the rules. The body may only call the builder.

```csharp
public interface IValidatorDefinition<T>
{
    public abstract void Validate(
        IValidationBuilder<T> v)
    {
        // ...
    }
}
```

## Parameters

- `v` ([IValidationBuilder<T>](/LaunchPad/pr-preview/pr-3371/api/rocket.surgery.launchpad.foundation/ivalidationbuilder-1.md))
  The builder.
