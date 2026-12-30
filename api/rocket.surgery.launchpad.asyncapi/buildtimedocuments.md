# BuildTimeDocuments

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/api/rocket.surgery.launchpad.asyncapi.md)
- Version: `2.0.1-beta.663`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.07caf6102a444e5474c089854ee3e780a5e47b7b/src/AsyncApi/BuildTimeDocuments.cs)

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

- [Initialize(Assembly)](/LaunchPad/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments/methods.md#initialize-assembly) `static` -- Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
