# NotAuthenticatedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/NotAuthenticatedException.cs)
- Inherits: [ProblemDetailsException](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/problemdetailsexception.md)

The caller isn't signed in: what a stream or a request with no response throws where an operation that answers once returns its [Unauthorized](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/unauthorized.md) case. HTTP 401, gRPC `Unauthenticated`, GraphQL `UNAUTHENTICATED`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class NotAuthenticatedException
    : Rocket.Surgery.LaunchPad.Foundation.ProblemDetailsException
{
    // ...
}
```

## Remarks

A caller who is signed in and may not do this is a [NotAuthorizedException](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthorizedexception.md).

## Constructors

- [NotAuthenticatedException(string)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthenticatedexception/constructors.md#constructor-string) -- Initializes a new instance of the [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md) class.
- [NotAuthenticatedException(string, Exception)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthenticatedexception/constructors.md#constructor-string-exception) -- Initializes a new instance of the [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md) class.
- [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthenticatedexception/constructors.md#constructor) -- Initializes a new instance of the [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md) class.

## See Also

- `Exception`
