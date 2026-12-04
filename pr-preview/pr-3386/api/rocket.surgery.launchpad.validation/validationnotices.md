# ValidationNotices

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1336`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.50c3295b144fdb13ae78e5e431dd3431c637845e/src/Validation/ValidationNotices.cs)

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidationNotices
{
    // ...
}
```

## Remarks

One for each request. A transport begins it ( [ValidationNotices.Begin](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/methods.md#begin)) before the request is handled, and the integration packages register it scoped as the one of the request being handled ( [ValidationNotices.Current](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/properties.md#current)), so a handler that runs in a scope of its own, as a GraphQL resolver does, still adds to the notices its response is sent with.

## Constructors

- [ValidationNotices](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/constructors.md#constructor)

## Properties

- [Current](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/properties.md#current) : [ValidationNotices?](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices.md) `static` `get` -- The notices of the request being handled, if a transport began them.
- [IsEmpty](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/properties.md#isempty) : `bool` `get` -- Whether there is nothing to send.

## Methods

- [Add(ValidationResult)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/methods.md#add-validationresult) -- Adds what a result holds that is not an error.
- [Begin](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/methods.md#begin) : [ValidationNotices](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices.md) `static` -- Begins the notices of a request: they are [ValidationNotices.Current](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/properties.md#current) for everything the caller awaits from here on.
- [ToList](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices/methods.md#tolist) : [IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationfailure.md) -- The warnings and information so far.
