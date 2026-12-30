# ValidationFailureDetail

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1594`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)
- Implements: `IEquatable<ValidationFailureDetail>`

One rule a request did not meet.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Validation;

public record ValidationFailureDetail
    : System.IEquatable<Rocket.Surgery.LaunchPad.AspNetCore.Validation.ValidationFailureDetail>
{
    // ...
}
```

## Constructors

- [ValidationFailureDetail(string, string, string, string, IDictionary<string, string?>)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/constructors.md#constructor-string-string-string-string-idictionary-string-string) -- One rule a request did not meet.

## Properties

- [Arguments](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/properties.md#arguments) : `IDictionary<string, string?>` `get; init` -- The values of the message's placeholders, as text, for a client that writes the message itself.
- [Code](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/properties.md#code) : `string` `get; init` -- The rule's code, which stays the same whatever the message says.
- [Message](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/properties.md#message) : `string` `get; init` -- The message.
- [Path](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/properties.md#path) : `string` `get; init` -- The member the rule is about, from the request: `Stages[2].Thrust`.
- [Severity](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/properties.md#severity) : `string` `get; init` -- How serious it is: `Error`, `Warning` or `Info`.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#clone) : [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md) `virtual`
- [Deconstruct(string, string, string, string, IDictionary<string, string?>)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#deconstruct-string-string-string-string-idictionary-string-string)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(ValidationFailureDetail?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#equals-validationfailuredetail) : `bool` `virtual` -- Indicates whether the current object is equal to another object of the same type.
- [From(ValidationFailure)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#from-validationfailure) : [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md) `static` -- Creates the detail of a failure.
- [GetHashCode](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(ValidationFailureDetail?, ValidationFailureDetail?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#op-equality-validationfailuredetail-validationfailuredetail) : `bool` `static`
- [op_Inequality(ValidationFailureDetail?, ValidationFailureDetail?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#op-inequality-validationfailuredetail-validationfailuredetail) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail/methods.md#tostring) : `string` -- Returns a string that represents the current object.
