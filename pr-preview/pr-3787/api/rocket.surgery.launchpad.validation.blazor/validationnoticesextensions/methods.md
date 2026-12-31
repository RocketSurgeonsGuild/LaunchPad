# ValidationNoticesExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [ValidationNoticesExtensions](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.validation.blazor/validationnoticesextensions.md)
- Kind: `Methods`
- Members: `2`

The warnings and information a [LaunchPadValidator](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md) found, for a component that shows them its own way: draw them again when `EditContext.OnValidationStateChanged` is raised.

<a id="getvalidationnotices"></a>
<a id="getvalidationnotices-editcontext"></a>

## GetValidationNotices(EditContext)

- Name: `GetValidationNotices(EditContext)`
- Modifiers: `extension`
- Returns: `IReadOnlyList<ValidationFailure>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/foundation/src/Validation.Blazor/ValidationNoticesExtensions.cs#L19-L20)

The warnings and information of the whole form.

```csharp
public static class ValidationNoticesExtensions
{
    public static IReadOnlyList<ValidationFailure> GetValidationNotices(
        this EditContext editContext)
    {
        // ...
    }
}
```

## Parameters

- `editContext` (`EditContext`)
  The form's context.

## Returns

`IReadOnlyList<ValidationFailure>` -- The failures that keep nobody from submitting the form.

<a id="getvalidationnotices-editcontext-fieldidentifier"></a>

## GetValidationNotices(EditContext, FieldIdentifier)

- Name: `GetValidationNotices(EditContext, FieldIdentifier)`
- Modifiers: `extension`
- Returns: `IReadOnlyList<ValidationFailure>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/foundation/src/Validation.Blazor/ValidationNoticesExtensions.cs#L31-L32)

The warnings and information of a field.

```csharp
public static class ValidationNoticesExtensions
{
    public static IReadOnlyList<ValidationFailure> GetValidationNotices(
        this EditContext editContext,
        FieldIdentifier field)
    {
        // ...
    }
}
```

## Parameters

- `editContext` (`EditContext`)
  The form's context.
- `field` (`FieldIdentifier`)
  The field.

## Returns

`IReadOnlyList<ValidationFailure>` -- The failures that keep nobody from submitting the form.
