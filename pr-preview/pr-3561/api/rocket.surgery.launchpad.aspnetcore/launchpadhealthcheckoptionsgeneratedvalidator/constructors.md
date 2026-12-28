# LaunchPadHealthCheckOptionsGeneratedValidator Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadHealthCheckOptionsGeneratedValidator](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator.md)
- Kind: `Constructors`
- Members: `1`

Validates a [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.

<a id="constructor"></a>
<a id="constructor-ivalidationmessageprovider"></a>

## LaunchPadHealthCheckOptionsGeneratedValidator(IValidationMessageProvider?)

- Name: `Constructor(IValidationMessageProvider?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptionsGeneratedValidator.g.cs#L21)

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
