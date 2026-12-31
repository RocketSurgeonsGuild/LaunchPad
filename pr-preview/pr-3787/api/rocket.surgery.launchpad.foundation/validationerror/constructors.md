# ValidationError Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationError](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/validationerror.md)
- Kind: `Constructors`
- Members: `1`

One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## ValidationError(string, string)

- Name: `Constructor(string, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/foundation/src/Foundation/Problems.cs#L58-L64)

One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

```csharp
public record ValidationError
{
    public ValidationError(
        string Code,
        string Message)
    {
        // ...
    }
}
```

## Parameters

- `Code` (`string`)
  What is wrong, for a program: it stays the same whatever the message says. For a rule of a validator, the rule's code ( `MaxLength`).
- `Message` (`string`)
  What is wrong, for a person.
