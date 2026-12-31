# ValidationLimits

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Validation/ValidationLimits.cs)

How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`; a value that makes no sense stops the application when it starts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidationLimits
{
    // ...
}
```

## Remarks

Where a list is cut, its last entry is of the code [ValidationLimits.MoreFailures](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/fields.md#morefailures) and says so. No limit lets an invalid value through: validation goes on until it is certain whether there is an error.

## Constructors

- [ValidationLimits](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/constructors.md#constructor)

## Properties

- [MaxDetailSize](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxdetailsize) : `int` `get; set` -- The size of the detail of gRPC's status, in bytes as it is sent: 1024 unless the application says otherwise.
- [MaxFailures](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailures) : `int` `get; set` -- How many failures a result has at most, warnings and information included: 100 unless the application says otherwise. Validation stops at the first failure that is one too many, once there is an error.
- [MaxFailuresSize](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailuressize) : `int` `get; set` -- The size of gRPC's `validation-failures-bin` trailer, in bytes as it is sent: 4096 unless the application says otherwise.
- [MaxNoticesSize](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxnoticessize) : `int` `get; set` -- The size of the `Validation-Notices` header and of the `validation-notices-bin` trailer, in bytes as they are sent: 1024 unless the application says otherwise.
- [MaxPatternTime](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxpatterntime) : `TimeSpan` `get; set` -- How long the patterns of one request may take altogether: 2 seconds unless the application says otherwise. A pattern that isn't done by then has failed, and so has each one that comes after. The time is looked at before each pattern, so the last one can take as long again.

## Methods

- [Begin](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/methods.md#begin) : [ValidationLimitsScope](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimitsscope.md) -- Applies the limits to everything that is validated until the result is disposed, together: the patterns share one [ValidationLimits.MaxPatternTime](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxpatterntime). LaunchPad's mediator behaviors, transports and form component do this; an application that calls an `Validation.IValidator`1` itself can use [ValidationLimits.ValidateAsync(IValidator<T>, T, CancellationToken)](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/methods.md#validateasync-ivalidator-t-t-cancellationtoken), and has no limit for all patterns together otherwise. Where limits already apply this does nothing: the outer ones count for the whole request.
- [ValidateAsync(IValidator<T>, T, CancellationToken)](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/methods.md#validateasync-ivalidator-t-t-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates a value within the limits.

## Fields

- [MoreFailures](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits/fields.md#morefailures) : `string` `static` -- The code of the entry that ends a list that was cut. An [IValidationMessageProvider](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider.md) can replace its message.
