# BuildTimeDocuments Methods

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [BuildTimeDocuments](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments.md)
- Kind: `Methods`
- Members: `1`

Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).

<a id="initialize"></a>

## Initialize

- Name: `Initialize`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3568-merge.Sha.3a084ee87f10be02d49dfee7fc849867414f6180/src/AsyncApi/BuildTimeDocuments.cs#L29-L30)

Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.

```csharp
public static class BuildTimeDocuments
{
    public static void Initialize()
    {
        // ...
    }
}
```

## Remarks

The build's tool runs the application and asks the first loaded assembly that has a document provider for the documents. That order, the one of `AppDomain.GetAssemblies`, is documented nowhere. Were it to change, the build would write the OpenAPI documents only.
