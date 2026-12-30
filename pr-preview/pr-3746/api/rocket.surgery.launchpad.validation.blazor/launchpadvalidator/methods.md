# LaunchPadValidator Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [LaunchPadValidator](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md)
- Kind: `Methods`
- Members: `1`

Validates the model of the surrounding `Forms.EditForm` with the validator LaunchPad generated for it, and reports the failures through the form's `Forms.EditContext` so the validation summary and messages show them.

<a id="dispose"></a>

## Dispose

- Name: `Dispose`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/foundation/src/Validation.Blazor/LaunchPadValidator.cs#L56)

Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.

```csharp
public sealed class LaunchPadValidator
{
    public void Dispose()
    {
        // ...
    }
}
```
