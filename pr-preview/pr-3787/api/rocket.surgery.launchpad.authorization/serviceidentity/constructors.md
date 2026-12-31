# ServiceIdentity Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization.md)
- Type: [ServiceIdentity](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization/serviceidentity.md)
- Kind: `Constructors`
- Members: `1`

Who background work is: a name and the scopes it has. Open a service scope with one, and the requests sent in that scope are the service's.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## ServiceIdentity(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/foundation/src/Authorization/ServiceIdentity.cs#L33-L65)

A service identity.

```csharp
public sealed class ServiceIdentity
{
    public ServiceIdentity(
        string name,
        params string[] scopes)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string`)
  Its name, which the log shows as `service:{name}`.
- `scopes` (`string[]`)
  The scopes it has. Without any it may send what asks for a signed-in caller only.

## Exceptions

- `ArgumentException` -- The name is blank, or a scope is blank or has white space in it.
