# ApiDocument Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [ApiDocument](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/apidocument.md)
- Kind: `Properties`
- Members: `2`

A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.

<a id="title"></a>

## Title

- Name: `Title`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.b4e4a20ca9a0be03694e039be1f4adc79db64726/foundation/src/AspNetCore/ApiDocument.cs)

The document's name in the viewer's list. An OpenAPI document is listed by its name ( `internal`, `public-v2`), so a document of another kind with the same name needs a title that says what it is.

```csharp
public string Title { get; init; }
```

<a id="url"></a>

## Url

- Name: `Url`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.b4e4a20ca9a0be03694e039be1f4adc79db64726/foundation/src/AspNetCore/ApiDocument.cs)

Where the document is served: a path from the root of the application ( `/asyncapi/internal.json`), to which the viewer adds the path base the application runs under, or an absolute `http` or `https` URL.

```csharp
public string Url { get; init; }
```
