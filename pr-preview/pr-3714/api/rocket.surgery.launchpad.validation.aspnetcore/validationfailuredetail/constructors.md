# ValidationFailureDetail Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md)
- Kind: `Constructors`
- Members: `1`

One rule a request did not meet.

<a id="constructor"></a>
<a id="constructor-string-string-string-string-idictionary-string-string"></a>

## ValidationFailureDetail(string, string, string, string, IDictionary<string, string?>)

- Name: `Constructor(string, string, string, string, IDictionary<string, string?>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2c2f48de87432074434a9589b1f2c44f0fc87234/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs#L61)

One rule a request did not meet.

```csharp
public record ValidationFailureDetail
{
    public ValidationFailureDetail(
        string Path,
        string Code,
        string Message,
        string Severity,
        IDictionary<string, string?> Arguments)
    {
        // ...
    }
}
```

## Parameters

- `Path` (`string`)
  The member the rule is about, from the request: `Stages[2].Thrust`.
- `Code` (`string`)
  The rule's code, which stays the same whatever the message says.
- `Message` (`string`)
  The message.
- `Severity` (`string`)
  How serious it is: `Error`, `Warning` or `Info`.
- `Arguments` (`IDictionary<string, string?>`)
  The values of the message's placeholders, as text, for a client that writes the message itself.
