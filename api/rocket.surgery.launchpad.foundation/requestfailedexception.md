# RequestFailedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.578`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ea7dcd9e006b61e4b9e3e9ee5fb2688319077ec1/src/Foundation/RequestFailedException.cs)
- Inherits: [ProblemDetailsException](/LaunchPad/api/rocket.surgery.launchpad.foundation/problemdetailsexception.md)

An exception for failed requests, with overloads to take additional details

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public class RequestFailedException
    : Rocket.Surgery.LaunchPad.Foundation.ProblemDetailsException
{
    // ...
}
```

## Remarks

This data can then be used to surface information to the user through something like problem details.

## Constructors

- [RequestFailedException(string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor-string) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.
- [RequestFailedException(string, Exception)](/LaunchPad/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor-string-exception) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.
- [RequestFailedException](/LaunchPad/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.

## See Also

- `Exception`
