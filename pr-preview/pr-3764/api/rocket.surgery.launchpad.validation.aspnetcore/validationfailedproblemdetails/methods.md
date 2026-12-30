# ValidationFailedProblemDetails Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Kind: `Methods`
- Members: `2`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about, and the warnings and information that came with them.

<a id="from"></a>
<a id="from-validationfailedexception"></a>

## From(ValidationFailedException)

- Name: `From(ValidationFailedException)`
- Modifiers: `static`
- Returns: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs#L22-L23)

Creates the problem details for the result of a `Validation.ValidationFailedException`.

```csharp
public class ValidationFailedProblemDetails
{
    public static ValidationFailedProblemDetails From(
        ValidationFailedException exception)
    {
        // ...
    }
}
```

## Parameters

- `exception` (`ValidationFailedException`)
  The exception.

## Returns

[ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- The problem details.

<a id="from-validationresult"></a>

## From(ValidationResult)

- Name: `From(ValidationResult)`
- Modifiers: `static`
- Returns: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs#L31-L39)

Creates the problem details for a result.

```csharp
public class ValidationFailedProblemDetails
{
    public static ValidationFailedProblemDetails From(
        ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `result` (`ValidationResult`)
  The result of a validation.

## Returns

[ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- The problem details.
