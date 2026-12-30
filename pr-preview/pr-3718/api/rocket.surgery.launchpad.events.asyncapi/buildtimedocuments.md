# BuildTimeDocuments

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.events.asyncapi.md)
- Version: `2.0.1-pr.1709`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/eventing/src/Events.AsyncApi/BuildTimeDocuments.cs)

Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AsyncApi;

public static class BuildTimeDocuments
{
    // ...
}
```

## Methods

- [Initialize(Assembly)](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.events.asyncapi/buildtimedocuments/methods.md#initialize-assembly) `static` -- Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
