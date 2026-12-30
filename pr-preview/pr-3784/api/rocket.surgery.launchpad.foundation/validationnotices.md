# ValidationNotices

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1659`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3784-merge.Sha.d5362c5a55bdd88df56417c1b69d0d0bdf1e37f1/foundation/src/Foundation/Validation/ValidationNotices.cs)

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

One for each request. A transport begins it ( [ValidationNotices.Begin(ValidationLimits?)](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#begin-validationlimits)) before the request is handled, and the integration packages register it scoped as the one of the request being handled ( [ValidationNotices.Current](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current)), so a handler that runs in a scope of its own, as a GraphQL resolver does, still adds to the notices its response is sent with.

## Constructors

- [ValidationNotices](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/constructors.md#constructor)

## Properties

- [Current](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current) : [ValidationNotices?](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices.md) `static` `get` -- The notices of the request being handled, if a transport began them.
- [IsEmpty](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#isempty) : `bool` `get` -- Whether there is nothing to send.
- [Limits](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#limits) : [ValidationLimits](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationlimits.md) `get` -- How many notices there are at most, and the sizes of what the transport answers with.

## Methods

- [Add(ValidationResult)](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#add-validationresult) -- Adds what a result holds that is not an error, unless the notices are complete.
- [Begin(ValidationLimits?)](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#begin-validationlimits) : [ValidationNotices](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices.md) `static` -- Begins the notices of a request: they are [ValidationNotices.Current](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current) for everything the caller awaits from here on.
- [Complete](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#complete) : [IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationfailure.md) -- Ends the notices: what is added from here on is dropped, as the response is on its way. A connection that stays open after its response has begun, as a WebSocket does, would otherwise gather what nobody will read.
- [ToList](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#tolist) : [IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validationfailure.md) -- The warnings and information so far.
