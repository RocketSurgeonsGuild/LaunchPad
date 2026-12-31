# NotAuthenticatedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation.md)
- Type: [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md)
- Kind: `Constructors`
- Members: `3`

The caller isn't signed in: what a stream or a request with no response throws where an operation that answers once returns its [Unauthorized](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/unauthorized.md) case. HTTP 401, gRPC `Unauthenticated`, GraphQL `UNAUTHENTICATED`.

<a id="constructor-string"></a>

## NotAuthenticatedException(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Foundation/NotAuthenticatedException.cs#L16)

Initializes a new instance of the [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md) class.

```csharp
public sealed class NotAuthenticatedException
{
    public NotAuthenticatedException(
        string message)
    {
        // ...
    }
}
```

## Parameters

- `message` (`string`)
  The message that describes the error.

<a id="constructor-string-exception"></a>

## NotAuthenticatedException(string, Exception)

- Name: `Constructor(string, Exception)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Foundation/NotAuthenticatedException.cs#L26)

Initializes a new instance of the [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md) class.

```csharp
public sealed class NotAuthenticatedException
{
    public NotAuthenticatedException(
        string message,
        Exception innerException)
    {
        // ...
    }
}
```

## Parameters

- `message` (`string`)
  The error message that explains the reason for the exception.
- `innerException` (`Exception`)
  The exception that is the cause of the current exception, or a null reference (Nothing in Visual Basic) if no inner exception is specified.

<a id="constructor"></a>

## NotAuthenticatedException

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Foundation/NotAuthenticatedException.cs#L31)

Initializes a new instance of the [NotAuthenticatedException](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/notauthenticatedexception.md) class.

```csharp
public sealed class NotAuthenticatedException
{
    public NotAuthenticatedException()
    {
        // ...
    }
}
```
