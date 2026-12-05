# ValidationFailedProblemDetails Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailedProblemDetails](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Kind: `Properties`
- Members: `2`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about, and the warnings and information that came with them.

<a id="errors"></a>

## Errors

- Name: `Errors`
- Modifiers: `get; init`
- Returns: `IDictionary<string, ValidationFailureDetail[]>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c980c1e1d3ab6a5c10cb14385dd59880864004ca/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The errors, by the path of the member each is about (empty for the request as a whole).

```csharp
public IDictionary<string, ValidationFailureDetail[]> Errors { get; init; }
```

<a id="notices"></a>

## Notices

- Name: `Notices`
- Modifiers: `get; init`
- Returns: `ValidationFailureDetail[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c980c1e1d3ab6a5c10cb14385dd59880864004ca/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The warnings and the information: what the validators had to say that did not reject the request.

```csharp
public ValidationFailureDetail[] Notices { get; init; }
```
