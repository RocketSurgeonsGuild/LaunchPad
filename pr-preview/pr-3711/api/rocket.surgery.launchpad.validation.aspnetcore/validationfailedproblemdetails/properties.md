# ValidationFailedProblemDetails Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Kind: `Properties`
- Members: `2`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about, and the warnings and information that came with them.

<a id="errors"></a>

## Errors

- Name: `Errors`
- Modifiers: `get; init`
- Returns: `IDictionary<string, ValidationFailureDetail[]>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The errors, by the path of the member each is about (empty for the request as a whole).

```csharp
public IDictionary<string, ValidationFailureDetail[]> Errors { get; init; }
```

<a id="notices"></a>

## Notices

- Name: `Notices`
- Modifiers: `get; init`
- Returns: `ValidationFailureDetail[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The warnings and the information: what the validators had to say that did not reject the request.

```csharp
public ValidationFailureDetail[] Notices { get; init; }
```
