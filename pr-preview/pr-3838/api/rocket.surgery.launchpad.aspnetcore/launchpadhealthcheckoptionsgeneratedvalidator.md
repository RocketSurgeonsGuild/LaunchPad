# LaunchPadHealthCheckOptionsGeneratedValidator

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs)
- Implements: `IValidateOptions<LaunchPadHealthCheckOptions>`, `IValidateMembers<LaunchPadHealthCheckOptions>`, `IValidator<LaunchPadHealthCheckOptions>`

Validates a [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.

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

- [LaunchPadHealthCheckOptionsGeneratedValidator(IValidationMessageProvider?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/constructors.md#constructor-ivalidationmessageprovider) -- Creates the validator.

## Properties

- [Manifest](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/properties.md#manifest) : `ValidationManifest` `static` `get` -- The rules of each member, as data.

## Methods

- [EnsureLivePath(string, ValidationSink)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensurelivepath-string-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.LivePath](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#livepath).
- [EnsurePath(string, ValidationSink)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensurepath-string-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.Path](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#path).
- [EnsurePort(int?, ValidationSink)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensureport-int-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.Port](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#port).
- [EnsureReadyPath(string, ValidationSink)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#ensurereadypath-string-validationsink) `static` -- The rules of [LaunchPadHealthCheckOptions.ReadyPath](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#readypath).
- [TryValidateMember(LaunchPadHealthCheckOptions, string, ValidationResult)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#tryvalidatemember-launchpadhealthcheckoptions-string-validationresult) : `bool` -- Validates one member, if none of its rules waits.
- [Validate(LaunchPadHealthCheckOptions)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validate-launchpadhealthcheckoptions) : `ValidationResult` -- Validates a value without waiting: none of the type's rules waits.
- [ValidateAsync(LaunchPadHealthCheckOptions, CancellationToken)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validateasync-launchpadhealthcheckoptions-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates a value.
- [ValidateDeclared(LaunchPadHealthCheckOptions, ValidationSink)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validatedeclared-launchpadhealthcheckoptions-validationsink) `static` -- Checks the rules declared for [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md) itself, and no others: the validator of a type that derives from it calls this.
- [ValidateMemberAsync(LaunchPadHealthCheckOptions, string, CancellationToken)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator/methods.md#validatememberasync-launchpadhealthcheckoptions-string-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates one member.
