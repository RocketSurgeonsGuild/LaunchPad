# LaunchPadValidator Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.blazor.md)
- Type: [LaunchPadValidator](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.blazor/launchpadvalidator.md)
- Kind: `Methods`
- Members: `1`

Validates the model of the surrounding `Forms.EditForm` with the validator LaunchPad generated for it, and reports the failures through the form's `Forms.EditContext` so the validation summary and messages show them.

<a id="dispose"></a>

## Dispose

- Name: `Dispose`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Validation.Blazor/LaunchPadValidator.cs#L48)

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
