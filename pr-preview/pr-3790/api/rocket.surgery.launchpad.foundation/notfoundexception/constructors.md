# NotFoundException Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation.md)
- Type: [NotFoundException](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/notfoundexception.md)
- Kind: `Constructors`
- Members: `3`

NotFoundException.

<a id="constructor-string"></a>

## NotFoundException(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/NotFoundException.cs#L14)

Initializes a new instance of the [NotFoundException](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/notfoundexception.md) class.

```csharp
public sealed class NotFoundException
{
    public NotFoundException(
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

## NotFoundException(string, Exception)

- Name: `Constructor(string, Exception)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/NotFoundException.cs#L24)

Initializes a new instance of the [NotFoundException](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/notfoundexception.md) class.

```csharp
public sealed class NotFoundException
{
    public NotFoundException(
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

## NotFoundException

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.b596cefe501cf0e22685455799ea943786d2bf8d/foundation/src/Foundation/NotFoundException.cs#L29)

Initializes a new instance of the [NotFoundException](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.foundation/notfoundexception.md) class.

```csharp
public sealed class NotFoundException
{
    public NotFoundException()
    {
        // ...
    }
}
```
