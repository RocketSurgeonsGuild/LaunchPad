# ValidationFailedProblemDetails Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md)
- Kind: `Properties`
- Members: `1`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about. The warnings and information that came with them are `Validation.ValidationNotices`, which travel in a header of the response.

<a id="errors"></a>

## Errors

- Name: `Errors`
- Modifiers: `get; init`
- Returns: `IReadOnlyDictionary<string, ValidationError[]>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3806-merge.Sha.181f99985af6ed6790984798182fc3a4d8262c47/foundation/src/Validation.AspNetCore/ValidationFailedProblemDetails.cs)

The errors, by the path of the member each is about (empty for the request as a whole): the same as in the `Foundation.UnprocessableEntity` case of a response.

```csharp
public IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; }
```
