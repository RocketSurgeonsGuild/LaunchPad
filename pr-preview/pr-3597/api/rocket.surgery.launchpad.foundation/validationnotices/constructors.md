# ValidationNotices Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Kind: `Constructors`
- Members: `1`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="constructor"></a>

## ValidationNotices

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3597-merge.Sha.1c6eabbafdb77a6aa652d5894e68fda736509b57/src/Foundation/Validation/ValidationNotices.cs#L17)

```csharp
public sealed class ValidationNotices
{
    public ValidationNotices()
    {
        // ...
    }
}
```
