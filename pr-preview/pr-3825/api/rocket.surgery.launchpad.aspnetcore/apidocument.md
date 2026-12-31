# ApiDocument

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/AspNetCore/ApiDocument.cs)
- Implements: `IEquatable<ApiDocument>`

A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore;

public sealed record ApiDocument
    : System.IEquatable<Rocket.Surgery.LaunchPad.AspNetCore.ApiDocument>
{
    // ...
}
```

## Remarks

A package or an application registers one for each document, as a singleton ( `services.AddSingleton(new ApiDocument("internal events", "/asyncapi/internal.json"))`), and serves the document itself. It needs no reference to the Scalar package: in an application without the viewer the registration does nothing.

The endpoint that serves the document is an operation of the application's OpenAPI documents unless it calls `ExcludeFromDescription()`.

The viewer lists the documents in the order they were registered. It tells an OpenAPI document from an AsyncAPI one by its content, so nothing here says which it is.

## Constructors

- [ApiDocument(string, string)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/constructors.md#constructor-string-string) -- A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.

## Properties

- [Title](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/properties.md#title) : `string` `get; init` -- The document's name in the viewer's list. An OpenAPI document is listed by its name ( `internal`, `public-v2`), so a document of another kind with the same name needs a title that says what it is.
- [Url](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/properties.md#url) : `string` `get; init` -- Where the document is served: a path from the root of the application ( `/asyncapi/internal.json`), to which the viewer adds the path base the application runs under, or an absolute `http` or `https` URL.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#clone) : [ApiDocument](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument.md)
- [Deconstruct(string, string)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#deconstruct-string-string)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(ApiDocument?)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#equals-apidocument) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(ApiDocument?, ApiDocument?)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#op-equality-apidocument-apidocument) : `bool` `static`
- [op_Inequality(ApiDocument?, ApiDocument?)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#op-inequality-apidocument-apidocument) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/apidocument/methods.md#tostring) : `string` -- Returns a string that represents the current object.
