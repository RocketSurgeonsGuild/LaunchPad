# BuildTimeDocuments

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.asyncapi.md)
- Version: `2.0.1-pr.1455`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.2b1ab157019144fc96e3ffa326875c75844c5e26/src/AsyncApi/BuildTimeDocuments.cs)

Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

public static class BuildTimeDocuments
{
    // ...
}
```

## Methods

- [Initialize](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments/methods.md#initialize) `static` -- Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
