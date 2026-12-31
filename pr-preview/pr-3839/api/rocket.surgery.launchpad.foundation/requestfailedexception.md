# RequestFailedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/foundation/src/Foundation/RequestFailedException.cs)
- Inherits: [ProblemDetailsException](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/problemdetailsexception.md)

An exception for failed requests, with overloads to take additional details

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class RequestFailedException
    : Rocket.Surgery.LaunchPad.Foundation.ProblemDetailsException
{
    // ...
}
```

## Remarks

This data can then be used to surface information to the user through something like problem details.

## Constructors

- [RequestFailedException(string)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor-string) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.
- [RequestFailedException(string, Exception)](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor-string-exception) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.
- [RequestFailedException](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.

## See Also

- `Exception`
