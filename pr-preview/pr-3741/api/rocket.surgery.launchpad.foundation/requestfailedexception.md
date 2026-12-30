# RequestFailedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1784`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Foundation/RequestFailedException.cs)
- Inherits: [ProblemDetailsException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/problemdetailsexception.md)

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

- [RequestFailedException(string)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor-string) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.
- [RequestFailedException(string, Exception)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor-string-exception) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.
- [RequestFailedException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/requestfailedexception/constructors.md#constructor) -- Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.

## See Also

- `Exception`
