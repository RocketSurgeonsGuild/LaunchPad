# ValidationFailedProblemDetails Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Kind: `Methods`
- Members: `2`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about. The warnings and information that came with them are `Validation.ValidationNotices`, which travel in a header of the response.

<a id="from"></a>
<a id="from-validationfailedexception"></a>

## From(ValidationFailedException)

- Name: `From(ValidationFailedException)`
- Modifiers: `static`
- Returns: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/foundation/src/Validation.AspNetCore/ValidationFailedProblemDetails.cs#L22-L23)

Creates the problem details for the result of a `Validation.ValidationFailedException`.

```csharp
public sealed class ValidationFailedProblemDetails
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

[ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- The problem details.

<a id="from-validationresult"></a>

## From(ValidationResult)

- Name: `From(ValidationResult)`
- Modifiers: `static`
- Returns: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/foundation/src/Validation.AspNetCore/ValidationFailedProblemDetails.cs#L31-L36)

Creates the problem details for a result.

```csharp
public sealed class ValidationFailedProblemDetails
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

[ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- The problem details.
