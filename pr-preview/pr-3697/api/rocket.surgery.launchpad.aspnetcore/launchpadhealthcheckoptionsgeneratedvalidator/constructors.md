# LaunchPadHealthCheckOptionsGeneratedValidator Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3697/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadHealthCheckOptionsGeneratedValidator](/LaunchPad/pr-preview/pr-3697/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator.md)
- Kind: `Constructors`
- Members: `1`

Validates a [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3697/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.

<a id="constructor"></a>
<a id="constructor-ivalidationmessageprovider"></a>

## LaunchPadHealthCheckOptionsGeneratedValidator(IValidationMessageProvider?)

- Name: `Constructor(IValidationMessageProvider?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3697-merge.Sha.59d1cf11fa265f261138de0f481b935b26461af0/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptionsGeneratedValidator.g.cs#L21)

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
