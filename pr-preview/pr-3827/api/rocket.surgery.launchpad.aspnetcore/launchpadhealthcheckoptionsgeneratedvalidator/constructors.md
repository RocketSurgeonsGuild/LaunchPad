# LaunchPadHealthCheckOptionsGeneratedValidator Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadHealthCheckOptionsGeneratedValidator](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator.md)
- Kind: `Constructors`
- Members: `1`

Validates a [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.

<a id="constructor"></a>
<a id="constructor-ivalidationmessageprovider"></a>

## LaunchPadHealthCheckOptionsGeneratedValidator(IValidationMessageProvider?)

- Name: `Constructor(IValidationMessageProvider?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L30)

Creates the validator.

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public LaunchPadHealthCheckOptionsGeneratedValidator(
        IValidationMessageProvider? messages = null)
    {
        // ...
    }
}
```

## Parameters

- `messages` (`IValidationMessageProvider?`) `optional`
  What replaces the rules' messages, if anything does.
