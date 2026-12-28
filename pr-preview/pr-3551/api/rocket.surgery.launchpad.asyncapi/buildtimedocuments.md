# BuildTimeDocuments

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.asyncapi.md)
- Version: `2.0.1-pr.1452`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.4715f9190e2017124c4c2bcb211f15fda6f7fcf9/src/AsyncApi/BuildTimeDocuments.cs)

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

- [Initialize](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments/methods.md#initialize) `static` -- Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
