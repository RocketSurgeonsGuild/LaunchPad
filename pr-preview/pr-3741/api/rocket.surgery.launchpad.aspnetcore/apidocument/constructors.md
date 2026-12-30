# ApiDocument Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [ApiDocument](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.aspnetcore/apidocument.md)
- Kind: `Constructors`
- Members: `1`

A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## ApiDocument(string, string)

- Name: `Constructor(string, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/AspNetCore/ApiDocument.cs#L31)

A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.

```csharp
public record ApiDocument
{
    public ApiDocument(
        string Title,
        string Url)
    {
        // ...
    }
}
```

## Parameters

- `Title` (`string`)
  The document's name in the viewer's list. An OpenAPI document is listed by its name ( `internal`, `public-v2`), so a document of another kind with the same name needs a title that says what it is.
- `Url` (`string`)
  Where the document is served: a path from the root of the application ( `/asyncapi/internal.json`), to which the viewer adds the path base the application runs under, or an absolute `http` or `https` URL.

## Remarks

A package or an application registers one for each document, as a singleton ( `services.AddSingleton(new ApiDocument("internal events", "/asyncapi/internal.json"))`), and serves the document itself. It needs no reference to the Scalar package: in an application without the viewer the registration does nothing.

The endpoint that serves the document is an operation of the application's OpenAPI documents unless it calls `ExcludeFromDescription()`.

The viewer lists the documents in the order they were registered. It tells an OpenAPI document from an AsyncAPI one by its content, so nothing here says which it is.
