# ValidationNotices Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationnotices.md)
- Kind: `Constructors`
- Members: `1`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="constructor"></a>

## ValidationNotices

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.13067ed179975e0ecd902562eb03d727fc8284ff/src/Validation/ValidationNotices.cs#L17)

```csharp
public sealed class ValidationNotices
{
    public ValidationNotices()
    {
        // ...
    }
}
```
