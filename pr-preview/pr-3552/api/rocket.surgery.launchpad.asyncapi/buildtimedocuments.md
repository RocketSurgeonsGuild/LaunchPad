# BuildTimeDocuments

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.asyncapi.md)
- Version: `2.0.1-pr.1481`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.937cd0d828b6f765016a96b8afe8fe4963f8720d/src/AsyncApi/BuildTimeDocuments.cs)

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

- [Initialize](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments/methods.md#initialize) `static` -- Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
