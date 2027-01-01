# LaunchPadHealthCheckOptionsGeneratedValidator

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-beta.751`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs)
- Implements: `IValidateOptions<LaunchPadHealthCheckOptions>`, `IValidateMembers<LaunchPadHealthCheckOptions>`, `IValidator<LaunchPadHealthCheckOptions>`

Validates a [LaunchPadHealthCheckOptions](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks;

public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
    : Microsoft.Extensions.Options.IValidateOptions<Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions>,
      Rocket.Surgery.LaunchPad.Validation.IValidateMembers<Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions>,
      Rocket.Surgery.LaunchPad.Validation.IValidator<Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions>
{
    // ...
}
```

## Constructors

- [LaunchPadHealthCheckOptionsGeneratedValidator(IValidationMessageProvider?)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/constructors.md#constructor-ivalidationmessageprovider) -- Creates the validator.

## Properties

- [Manifest](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/properties.md#manifest) : `ValidationManifest` `static` `get` -- The rules of each member, as data.

## Methods

- [EnsureLivePath(string, ValidationSink)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensurelivepath-string-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.LivePath](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#livepath).
- [EnsurePath(string, ValidationSink)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensurepath-string-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.Path](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#path).
- [EnsurePort(int?, ValidationSink)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensureport-int-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.Port](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#port).
- [EnsureReadyPath(string, ValidationSink)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensurereadypath-string-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.ReadyPath](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#readypath).
- [TryValidateMember(LaunchPadHealthCheckOptions, string, ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#tryvalidatemember-launchpadhealthcheckoptions-string-validationresult) : `bool` -- Validates one member, if none of its rules waits.
- [Validate(LaunchPadHealthCheckOptions)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validate-launchpadhealthcheckoptions) : `ValidationResult` -- Validates a value without waiting: none of the type's rules waits.
- [ValidateAsync(LaunchPadHealthCheckOptions, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validateasync-launchpadhealthcheckoptions-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates a value.
- [ValidateDeclared(LaunchPadHealthCheckOptions, ValidationSink)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validatedeclared-launchpadhealthcheckoptions-validationsink) `static` -- Checks the rules declared for [LaunchPadHealthCheckOptions](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md) itself, and no others: the validator of a type that derives from it calls this.
- [ValidateMemberAsync(LaunchPadHealthCheckOptions, string, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validatememberasync-launchpadhealthcheckoptions-string-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates one member.
