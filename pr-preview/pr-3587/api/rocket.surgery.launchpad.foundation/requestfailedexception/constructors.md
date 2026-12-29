# RequestFailedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation.md)
- Type: [RequestFailedException](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation/requestfailedexception.md)
- Kind: `Constructors`
- Members: `3`

An exception for failed requests, with overloads to take additional details

<a id="constructor-string"></a>

## RequestFailedException(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3587-merge.Sha.c1c504fb07d7a5ad186716671d297322fbb23e9a/src/Foundation/RequestFailedException.cs#L17)

Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.

```csharp
public class RequestFailedException
{
    public RequestFailedException(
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

## RequestFailedException(string, Exception)

- Name: `Constructor(string, Exception)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3587-merge.Sha.c1c504fb07d7a5ad186716671d297322fbb23e9a/src/Foundation/RequestFailedException.cs#L27)

Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.

```csharp
public class RequestFailedException
{
    public RequestFailedException(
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

## RequestFailedException

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3587-merge.Sha.c1c504fb07d7a5ad186716671d297322fbb23e9a/src/Foundation/RequestFailedException.cs#L32)

Initializes a new instance of the [RequestFailedException](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.foundation/requestfailedexception.md) class.

```csharp
public class RequestFailedException
{
    public RequestFailedException()
    {
        // ...
    }
}
```
