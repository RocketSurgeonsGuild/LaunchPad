# ValidationNotices

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/foundation/src/Foundation/Validation/ValidationNotices.cs)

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

One for each request. A transport begins it ( [ValidationNotices.Begin](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#begin)) before the request is handled, and the integration packages register it scoped as the one of the request being handled ( [ValidationNotices.Current](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current)), so a handler that runs in a scope of its own, as a GraphQL resolver does, still adds to the notices its response is sent with.

## Constructors

- [ValidationNotices](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/constructors.md#constructor)

## Properties

- [Current](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current) : [ValidationNotices?](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices.md) `static` `get` -- The notices of the request being handled, if a transport began them.
- [IsEmpty](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#isempty) : `bool` `get` -- Whether there is nothing to send.

## Methods

- [Add(ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#add-validationresult) -- Adds what a result holds that is not an error.
- [Begin](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#begin) : [ValidationNotices](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices.md) `static` -- Begins the notices of a request: they are [ValidationNotices.Current](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current) for everything the caller awaits from here on.
- [ToList](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationnotices/methods.md#tolist) : [IReadOnlyList<ValidationFailure>](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationfailure.md) -- The warnings and information so far.
