# NotAuthorizedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation.md)
- Type: [NotAuthorizedException](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/notauthorizedexception.md)
- Kind: `Constructors`
- Members: `3`

NotAuthorizedException.

<a id="constructor-string"></a>

## NotAuthorizedException(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.3f44bcb278ba5fc08b5c2f15e142aaa007e2d66d/src/Foundation/NotAuthorizedException.cs#L14)

Initializes a new instance of the [NotAuthorizedException](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/notauthorizedexception.md) class.

```csharp
public class NotAuthorizedException
{
    public NotAuthorizedException(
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

## NotAuthorizedException(string, Exception)

- Name: `Constructor(string, Exception)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.3f44bcb278ba5fc08b5c2f15e142aaa007e2d66d/src/Foundation/NotAuthorizedException.cs#L24)

Initializes a new instance of the [NotAuthorizedException](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/notauthorizedexception.md) class.

```csharp
public class NotAuthorizedException
{
    public NotAuthorizedException(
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

## NotAuthorizedException

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.3f44bcb278ba5fc08b5c2f15e142aaa007e2d66d/src/Foundation/NotAuthorizedException.cs#L29)

Initializes a new instance of the [NotAuthorizedException](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/notauthorizedexception.md) class.

```csharp
public class NotAuthorizedException
{
    public NotAuthorizedException()
    {
        // ...
    }
}
```
